using Microsoft.EntityFrameworkCore;
using TireCo.Core.Dtos;
using TireCo.Core.Entities;
using TireCo.Core.Enums;
using TireCo.Core.Exceptions;
using TireCo.Core.Interfaces;

namespace TireCo.Core.Services;

public class VehicleJobService(IDataAccess db, IStockMovementService movements) : IVehicleJobService
{
    public async Task<IReadOnlyList<JobListItem>> ListAsync(JobQuery q, CancellationToken ct)
    {
        var jobs = db.VehicleJobs.AsNoTracking().Include(j => j.Movements).AsQueryable();
        if (q.Status is { } status) jobs = jobs.Where(j => j.Status == status);
        if (!string.IsNullOrWhiteSpace(q.Search))
            jobs = jobs.Where(j => j.JobNumber.Contains(q.Search) || j.PlateNumber.Contains(q.Search));
        return (await jobs.OrderByDescending(j => j.DateOpened).ThenByDescending(j => j.JobId).ToListAsync(ct))
            .Select(j => new JobListItem(j.JobId, j.JobNumber, j.PlateNumber, j.Make, j.Model, j.DateOpened, j.Status, j.GetTotalPartsCost()))
            .ToList();
    }

    public async Task<JobDetail> GetAsync(int id, CancellationToken ct) => ToDetail(await FindAsync(id, ct, track: false));

    public async Task<JobDetail> OpenAsync(int userId, OpenJobRequest r, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var prefix = $"JOB-{now.Year}-";
        var last = await db.VehicleJobs.Where(j => j.JobNumber.StartsWith(prefix)).OrderByDescending(j => j.JobId)
            .Select(j => j.JobNumber).FirstOrDefaultAsync(ct);
        var next = last is null ? 1 : int.Parse(last[prefix.Length..]) + 1;

        // shortcut: two simultaneous opens can pick the same number; the unique index rejects the second (409, try again), upgrade to a sequence.
        var job = new VehicleJob
        {
            OpenedByUserId = userId, JobNumber = $"{prefix}{next:D4}", PlateNumber = r.PlateNumber.Trim(), Make = r.Make,
            Model = r.Model, DateOpened = now,
        };
        db.VehicleJobs.Add(job);
        await db.SaveChangesAsync(ct);
        return await GetAsync(job.JobId, ct);
    }

    public async Task<JobDetail> IssuePartAsync(int userId, int id, IssuePartRequest r, CancellationToken ct)
    {
        var job = await FindAsync(id, ct);
        if (job.Status != JobStatus.Open) throw new BusinessRuleException("Parts can only be issued to an open job.");
        var product = await db.Products.SingleOrDefaultAsync(p => p.ProductId == r.ProductId, ct)
            ?? throw new NotFoundException("Product not found.");
        if (!product.IsActive) throw new BusinessRuleException("Product is inactive.", nameof(r.ProductId));

        movements.Apply(product, new()
        {
            UserId = userId, JobId = id, MovementType = MovementType.StockOut, Quantity = -r.Quantity,
            Reason = $"Issued to {job.JobNumber}",
        });
        await db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task<JobDetail> CloseAsync(int id, CancellationToken ct)
    {
        var job = await FindAsync(id, ct);
        job.Close();
        await db.SaveChangesAsync(ct);
        return ToDetail(job);
    }

    private async Task<VehicleJob> FindAsync(int id, CancellationToken ct, bool track = true)
    {
        var jobs = db.VehicleJobs.Include(j => j.OpenedBy).Include(j => j.Movements).ThenInclude(m => m.Product).AsQueryable();
        return await (track ? jobs : jobs.AsNoTracking()).SingleOrDefaultAsync(j => j.JobId == id, ct)
            ?? throw new NotFoundException("Job not found.");
    }

    private static JobDetail ToDetail(VehicleJob j) => new(j.JobId, j.JobNumber, j.PlateNumber, j.Make, j.Model, j.DateOpened,
        j.DateClosed, j.Status, j.OpenedBy.FullName,
        j.Movements.Where(m => m.MovementType == MovementType.StockOut).OrderBy(m => m.MovementId)
            .Select(m => new JobPartDto(m.MovementId, m.ProductId, m.Product.Code, m.Product.Name, -m.Quantity, m.UnitPrice,
                -m.Quantity * m.UnitPrice, m.MovementDate)).ToList(),
        j.GetTotalPartsCost());
}
