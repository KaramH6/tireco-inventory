using System.ComponentModel.DataAnnotations;

namespace TireCo.Core.Dtos;

// Used for both GET and PUT /api/settings.
public record SettingsDto(
    [Required, StringLength(100)] string GarageName,
    [Required, StringLength(10)] string Currency,
    [Range(0, 10000)] int DefaultMinimumStockLevel,
    [Range(6, 100)] int PasswordMinLength,
    [Range(1, 20)] int LockoutLimit,
    [Range(1, 480)] int SessionTimeoutMinutes);

public record UnitDto(int UnitId, string Name, string Abbreviation);
public record UnitRequest([Required, StringLength(50)] string Name, [Required, StringLength(10)] string Abbreviation);
