using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TireCo.Api.Auth;
using TireCo.Core.Dtos;
using TireCo.Core.Interfaces;

namespace TireCo.Api.Controllers;

// No PUT or DELETE on purpose: movements are never edited or removed.
[ApiController, Route("api/stock-movements"), Authorize(Roles = Roles.ManagerOrStorekeeper)]
public class StockMovementsController(IStockMovementService movements) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<MovementDto>> List([FromQuery] MovementQuery query, CancellationToken ct) => movements.ListAsync(query, ct);

    [HttpPost("stock-in")]
    public Task<MovementResult> StockIn(StockInRequest request, CancellationToken ct) => movements.StockInAsync(User.GetUserId(), request, ct);

    [HttpPost("stock-out")]
    public Task<MovementResult> StockOut(StockOutRequest request, CancellationToken ct) => movements.StockOutAsync(User.GetUserId(), request, ct);

    [HttpPost("adjustment"), Authorize(Roles = Roles.Manager)]
    public Task<MovementResult> Adjust(AdjustmentRequest request, CancellationToken ct) => movements.AdjustAsync(User.GetUserId(), request, ct);
}
