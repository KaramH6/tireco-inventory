using System.ComponentModel.DataAnnotations;
using TireCo.Core.Enums;

namespace TireCo.Core.Dtos;

public record OpenJobRequest(
    [Required, StringLength(20)] string PlateNumber,
    [Required, StringLength(50)] string Make,
    [Required, StringLength(50)] string Model);

public record JobQuery(JobStatus? Status, string? Search);

public record JobListItem(int JobId, string JobNumber, string PlateNumber, string Make, string Model,
    DateTime DateOpened, JobStatus Status, decimal TotalPartsCost);

public record JobPartDto(int MovementId, int ProductId, string ProductCode, string ProductName, int Quantity,
    decimal UnitPrice, decimal LineTotal, DateTime MovementDate);

public record JobDetail(int JobId, string JobNumber, string PlateNumber, string Make, string Model, DateTime DateOpened,
    DateTime? DateClosed, JobStatus Status, string OpenedByName, IReadOnlyList<JobPartDto> Parts, decimal TotalPartsCost);

public record IssuePartRequest(int ProductId, [Range(1, int.MaxValue)] int Quantity);
