using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TireCo.Core.Dtos;
using TireCo.Core.Entities;
using TireCo.Core.Exceptions;
using TireCo.Core.Interfaces;

namespace TireCo.Core.Services;

public class AuthService(IDataAccess db, IPasswordHasher<User> hasher, ITokenIssuer tokens) : IAuthService
{
    private const string BadCredentials = "Incorrect username or password.";

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        var user = await db.Users.Include(u => u.Role).SingleOrDefaultAsync(u => u.Username == request.Username, ct)
            ?? throw new UnauthorizedException(BadCredentials);

        // Status is checked before the password, so a locked account refuses even the right password.
        EnsureCanSignIn(user);

        if (hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
        {
            // Counted inside the database, so wrong passwords sent at the same moment cannot overwrite each other's count.
            var limit = await db.GetIntSettingAsync(SettingKeys.LockoutLimit, ct);
            await db.Users.Where(u => u.UserId == user.UserId).ExecuteUpdateAsync(s => s
                .SetProperty(u => u.FailedLoginCount, u => u.FailedLoginCount + 1)
                .SetProperty(u => u.IsLocked, u => u.FailedLoginCount + 1 >= limit), ct);
            throw new UnauthorizedException(BadCredentials);
        }

        user.FailedLoginCount = 0;
        await db.SaveChangesAsync(ct);
        return await IssueAsync(user, ct);
    }

    public async Task<AuthResponse> RefreshAsync(int userId, CancellationToken ct)
    {
        var user = await FindAsync(userId, ct);
        EnsureCanSignIn(user);
        return await IssueAsync(user, ct);
    }

    public async Task<CurrentUser> GetCurrentUserAsync(int userId, CancellationToken ct) =>
        ToCurrentUser(await FindAsync(userId, ct));

    public async Task ChangePasswordAsync(int userId, ChangePasswordRequest request, CancellationToken ct)
    {
        var user = await FindAsync(userId, ct);
        if (hasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword) == PasswordVerificationResult.Failed)
            throw new BusinessRuleException("Current password is incorrect.", nameof(request.CurrentPassword));

        await db.EnsurePasswordLengthAsync(request.NewPassword, nameof(request.NewPassword), ct);

        user.PasswordHash = hasher.HashPassword(user, request.NewPassword);
        await db.SaveChangesAsync(ct);
    }

    private static void EnsureCanSignIn(User user)
    {
        if (!user.IsActive) throw new ForbiddenException("This account is inactive. Contact an administrator.");
        if (user.IsLocked) throw new ForbiddenException("This account is locked. Contact an administrator.");
    }

    private async Task<User> FindAsync(int userId, CancellationToken ct) =>
        await db.Users.Include(u => u.Role).SingleOrDefaultAsync(u => u.UserId == userId, ct)
        ?? throw new NotFoundException("User not found.");

    private async Task<AuthResponse> IssueAsync(User user, CancellationToken ct)
    {
        var minutes = await db.GetIntSettingAsync(SettingKeys.SessionTimeoutMinutes, ct);
        var (token, expiresAt) = tokens.Issue(user, minutes);
        return new AuthResponse(token, expiresAt, ToCurrentUser(user));
    }

    private static CurrentUser ToCurrentUser(User u) => new(u.UserId, u.FullName, u.Username, u.Role.RoleName);
}
