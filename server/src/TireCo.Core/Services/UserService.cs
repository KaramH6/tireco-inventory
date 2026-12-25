using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TireCo.Core.Dtos;
using TireCo.Core.Entities;
using TireCo.Core.Exceptions;
using TireCo.Core.Interfaces;

namespace TireCo.Core.Services;

public class UserService(IDataAccess db, IPasswordHasher<User> hasher) : IUserService
{
    public async Task<IReadOnlyList<UserDto>> ListAsync(string? search, CancellationToken ct)
    {
        var users = db.Users.AsNoTracking().Include(u => u.Role).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            users = users.Where(u => u.FullName.Contains(search) || u.Username.Contains(search));
        return (await users.OrderBy(u => u.FullName).ToListAsync(ct)).Select(ToDto).ToList();
    }

    public async Task<UserDto> GetAsync(int id, CancellationToken ct) => ToDto(await FindAsync(id, ct));

    public async Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken ct)
    {
        await EnsureRoleAsync(request.RoleId, ct);
        var username = request.Username.Trim();   // the login screen trims too
        if (await db.Users.AnyAsync(u => u.Username == username, ct))
            throw new BusinessRuleException("Username is already taken.", nameof(request.Username));
        await db.EnsurePasswordLengthAsync(request.Password, nameof(request.Password), ct);

        var user = new User { FullName = request.FullName, Username = username, RoleId = request.RoleId };
        user.PasswordHash = hasher.HashPassword(user, request.Password);
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);
        return await GetAsync(user.UserId, ct);
    }

    public async Task<UserDto> UpdateAsync(int id, UpdateUserRequest request, int actingUserId, CancellationToken ct)
    {
        var user = await FindAsync(id, ct);
        await EnsureRoleAsync(request.RoleId, ct);
        // Otherwise the last administrator could demote themselves and lock everyone out of user management.
        if (id == actingUserId && request.RoleId != user.RoleId)
            throw new BusinessRuleException("You cannot change your own role.", "RoleId");
        user.FullName = request.FullName;
        user.RoleId = request.RoleId;
        await db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task<UserDto> SetActiveAsync(int id, bool active, int actingUserId, CancellationToken ct)
    {
        if (!active && id == actingUserId)
            throw new BusinessRuleException("You cannot deactivate your own account.");
        var user = await FindAsync(id, ct);
        user.IsActive = active;
        await db.SaveChangesAsync(ct);
        return ToDto(user);
    }

    public async Task ResetPasswordAsync(int id, ResetPasswordRequest request, CancellationToken ct)
    {
        var user = await FindAsync(id, ct);
        await db.EnsurePasswordLengthAsync(request.NewPassword, nameof(request.NewPassword), ct);
        user.PasswordHash = hasher.HashPassword(user, request.NewPassword);
        await db.SaveChangesAsync(ct);
    }

    public async Task<UserDto> UnlockAsync(int id, CancellationToken ct)
    {
        var user = await FindAsync(id, ct);
        user.IsLocked = false;
        user.FailedLoginCount = 0;
        await db.SaveChangesAsync(ct);
        return ToDto(user);
    }

    public async Task<IReadOnlyList<RoleDto>> ListRolesAsync(CancellationToken ct) =>
        await db.Roles.AsNoTracking().OrderBy(r => r.RoleId).Select(r => new RoleDto(r.RoleId, r.RoleName)).ToListAsync(ct);

    private async Task<User> FindAsync(int id, CancellationToken ct) =>
        await db.Users.Include(u => u.Role).SingleOrDefaultAsync(u => u.UserId == id, ct)
        ?? throw new NotFoundException("User not found.");

    private async Task EnsureRoleAsync(int roleId, CancellationToken ct)
    {
        if (!await db.Roles.AnyAsync(r => r.RoleId == roleId, ct))
            throw new BusinessRuleException("Role does not exist.", "RoleId");
    }

    private static UserDto ToDto(User u) => new(u.UserId, u.FullName, u.Username, u.RoleId, u.Role.RoleName, u.IsActive, u.IsLocked);
}
