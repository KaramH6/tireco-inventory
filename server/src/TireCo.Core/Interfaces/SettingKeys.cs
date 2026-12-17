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
}
