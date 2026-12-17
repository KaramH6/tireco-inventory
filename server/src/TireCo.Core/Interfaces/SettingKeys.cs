using Microsoft.EntityFrameworkCore;
namespace TireCo.Core.Interfaces;

public static class SettingKeys
{
    public const string GarageName = "GarageName";
    public const string Currency = "Currency";
    public const string DefaultMinimumStockLevel = "DefaultMinimumStockLevel";
    public const string PasswordMinLength = "PasswordMinLength";
    public const string LockoutLimit = "LockoutLimit";
    public const string SessionTimeoutMinutes = "SessionTimeoutMinutes";
}

public static class DataAccessExtensions
{
    public static async Task<int> GetIntSettingAsync(this IDataAccess db, string key, CancellationToken ct) =>
        int.Parse((await db.AppSettings.AsNoTracking().SingleAsync(s => s.SettingKey == key, ct)).SettingValue);

    public static async Task EnsurePasswordLengthAsync(this IDataAccess db, string password, string field, CancellationToken ct)
    {
        var min = await db.GetIntSettingAsync(SettingKeys.PasswordMinLength, ct);
        if (password.Length < min)
            throw new Exceptions.BusinessRuleException($"Password must be at least {min} characters.", field);
    }
}
