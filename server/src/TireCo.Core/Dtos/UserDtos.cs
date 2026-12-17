using System.ComponentModel.DataAnnotations;

namespace TireCo.Core.Dtos;

public record RoleDto(int RoleId, string RoleName);
public record UserDto(int UserId, string FullName, string Username, int RoleId, string RoleName, bool IsActive, bool IsLocked);
public record CreateUserRequest(
    [Required, StringLength(100)] string FullName,
    [Required, StringLength(50)] string Username,
    int RoleId,
    [Required, StringLength(100)] string Password);
public record UpdateUserRequest([Required, StringLength(100)] string FullName, int RoleId);
public record ResetPasswordRequest([Required, StringLength(100)] string NewPassword);
