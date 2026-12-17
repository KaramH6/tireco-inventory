using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TireCo.Api.Auth;
using TireCo.Core.Dtos;
using TireCo.Core.Interfaces;

namespace TireCo.Api.Controllers;

[ApiController, Route("api/auth"), Authorize]
public class AuthController(IAuthService auth) : ControllerBase
{
    [HttpPost("login"), AllowAnonymous]
    public Task<AuthResponse> Login(LoginRequest request, CancellationToken ct) => auth.LoginAsync(request, ct);

    [HttpPost("refresh")]
    public Task<AuthResponse> Refresh(CancellationToken ct) => auth.RefreshAsync(User.GetUserId(), ct);

    [HttpGet("me")]
    public Task<CurrentUser> Me(CancellationToken ct) => auth.GetCurrentUserAsync(User.GetUserId(), ct);

    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken ct)
    {
        await auth.ChangePasswordAsync(User.GetUserId(), request, ct);
        return NoContent();
    }
}
