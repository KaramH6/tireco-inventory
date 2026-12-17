using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TireCo.Api.Auth;
using TireCo.Core.Dtos;
using TireCo.Core.Interfaces;

namespace TireCo.Api.Controllers;

// Settings and units are readable by anyone signed in (the app needs them for pickers) and writable by the Administrator.
[ApiController, Route("api"), Authorize]
public class SettingsController(ISettingsService settings) : ControllerBase
{
    [HttpGet("settings")]
    public Task<SettingsDto> Get(CancellationToken ct) => settings.GetAsync(ct);

    [HttpPut("settings"), Authorize(Roles = Roles.Admin)]
    public Task<SettingsDto> Update(SettingsDto request, CancellationToken ct) => settings.UpdateAsync(User.GetUserId(), request, ct);

    [HttpGet("units")]
    public Task<IReadOnlyList<UnitDto>> ListUnits(CancellationToken ct) => settings.ListUnitsAsync(ct);

    [HttpPost("units"), Authorize(Roles = Roles.Admin)]
    public Task<UnitDto> CreateUnit(UnitRequest request, CancellationToken ct) => settings.CreateUnitAsync(request, ct);

    [HttpPut("units/{id:int}"), Authorize(Roles = Roles.Admin)]
    public Task<UnitDto> UpdateUnit(int id, UnitRequest request, CancellationToken ct) => settings.UpdateUnitAsync(id, request, ct);

    [HttpDelete("units/{id:int}"), Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> DeleteUnit(int id, CancellationToken ct)
    {
        await settings.DeleteUnitAsync(id, ct);
        return NoContent();
    }
}
