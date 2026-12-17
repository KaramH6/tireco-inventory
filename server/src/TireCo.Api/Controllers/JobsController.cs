using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TireCo.Api.Auth;
using TireCo.Core.Dtos;
using TireCo.Core.Interfaces;

namespace TireCo.Api.Controllers;

[ApiController, Route("api/jobs"), Authorize(Roles = Roles.ManagerOrStorekeeper)]
public class JobsController(IVehicleJobService jobs) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<JobListItem>> List([FromQuery] JobQuery query, CancellationToken ct) => jobs.ListAsync(query, ct);

    [HttpGet("{id:int}")]
    public Task<JobDetail> Get(int id, CancellationToken ct) => jobs.GetAsync(id, ct);

    [HttpPost]
    public Task<JobDetail> Open(OpenJobRequest request, CancellationToken ct) => jobs.OpenAsync(User.GetUserId(), request, ct);

    [HttpPost("{id:int}/parts")]
    public Task<JobDetail> IssuePart(int id, IssuePartRequest request, CancellationToken ct) => jobs.IssuePartAsync(User.GetUserId(), id, request, ct);

    [HttpPost("{id:int}/close")]
    public Task<JobDetail> Close(int id, CancellationToken ct) => jobs.CloseAsync(id, ct);
}
