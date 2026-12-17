using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TireCo.Api.Auth;
using TireCo.Core.Dtos;
using TireCo.Core.Interfaces;

namespace TireCo.Api.Controllers;

[ApiController, Route("api"), Authorize(Roles = Roles.Admin)]
public class UsersController(IUserService users) : ControllerBase
{
    [HttpGet("users")]
    public Task<IReadOnlyList<UserDto>> List([FromQuery] string? search, CancellationToken ct) => users.ListAsync(search, ct);

    [HttpGet("users/{id:int}")]
    public Task<UserDto> Get(int id, CancellationToken ct) => users.GetAsync(id, ct);

    [HttpPost("users")]
    public Task<UserDto> Create(CreateUserRequest request, CancellationToken ct) => users.CreateAsync(request, ct);

    [HttpPut("users/{id:int}")]
    public Task<UserDto> Update(int id, UpdateUserRequest request, CancellationToken ct) => users.UpdateAsync(id, request, User.GetUserId(), ct);

    [HttpPost("users/{id:int}/deactivate")]
    public Task<UserDto> Deactivate(int id, CancellationToken ct) => users.SetActiveAsync(id, false, User.GetUserId(), ct);

    [HttpPost("users/{id:int}/activate")]
    public Task<UserDto> Activate(int id, CancellationToken ct) => users.SetActiveAsync(id, true, User.GetUserId(), ct);

    [HttpPost("users/{id:int}/reset-password")]
    public async Task<IActionResult> ResetPassword(int id, ResetPasswordRequest request, CancellationToken ct)
    {
        await users.ResetPasswordAsync(id, request, ct);
        return NoContent();
    }

    [HttpPost("users/{id:int}/unlock")]
    public Task<UserDto> Unlock(int id, CancellationToken ct) => users.UnlockAsync(id, ct);

    [HttpGet("roles")]
    public Task<IReadOnlyList<RoleDto>> ListRoles(CancellationToken ct) => users.ListRolesAsync(ct);
}
