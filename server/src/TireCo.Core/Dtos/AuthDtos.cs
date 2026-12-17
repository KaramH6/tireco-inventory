using System.ComponentModel.DataAnnotations;

namespace TireCo.Core.Dtos;

public record LoginRequest([Required, StringLength(50)] string Username, [Required, StringLength(100)] string Password);
public record ChangePasswordRequest([Required, StringLength(100)] string CurrentPassword, [Required, StringLength(100)] string NewPassword);
public record CurrentUser(int UserId, string FullName, string Username, string Role);
public record AuthResponse(string Token, DateTime ExpiresAt, CurrentUser User);
