using Microsoft.EntityFrameworkCore;
using TireCo.Core.Dtos;
using TireCo.Core.Entities;
using TireCo.Core.Exceptions;
using TireCo.Core.Interfaces;

namespace TireCo.Core.Services;

public class SettingsService(IDataAccess db) : ISettingsService
{
    public async Task<SettingsDto> GetAsync(CancellationToken ct)
    {
        var s = await db.AppSettings.AsNoTracking().ToDictionaryAsync(x => x.SettingKey, x => x.SettingValue, ct);
        return new(s[SettingKeys.GarageName], s[SettingKeys.Currency], int.Parse(s[SettingKeys.DefaultMinimumStockLevel]),
            int.Parse(s[SettingKeys.PasswordMinLength]), int.Parse(s[SettingKeys.LockoutLimit]),
            int.Parse(s[SettingKeys.SessionTimeoutMinutes]));
    }

    public async Task<SettingsDto> UpdateAsync(int userId, SettingsDto settings, CancellationToken ct)
    {
        var values = new Dictionary<string, string>
        {
            [SettingKeys.GarageName] = settings.GarageName,
            [SettingKeys.Currency] = settings.Currency,
            [SettingKeys.DefaultMinimumStockLevel] = settings.DefaultMinimumStockLevel.ToString(),
            [SettingKeys.PasswordMinLength] = settings.PasswordMinLength.ToString(),
            [SettingKeys.LockoutLimit] = settings.LockoutLimit.ToString(),
            [SettingKeys.SessionTimeoutMinutes] = settings.SessionTimeoutMinutes.ToString(),
        };
        foreach (var row in await db.AppSettings.ToListAsync(ct))
            if (values.TryGetValue(row.SettingKey, out var value))
            {
                row.SettingValue = value;
                row.UpdatedByUserId = userId;
            }
        await db.SaveChangesAsync(ct);
        return settings;
    }

    public async Task<IReadOnlyList<UnitDto>> ListUnitsAsync(CancellationToken ct) =>
        await db.Units.AsNoTracking().OrderBy(u => u.Name).Select(u => new UnitDto(u.UnitId, u.Name, u.Abbreviation)).ToListAsync(ct);

    public async Task<UnitDto> CreateUnitAsync(UnitRequest request, CancellationToken ct)
    {
        var unit = new Unit();
        await SaveUnitAsync(unit, request, ct);
        return ToDto(unit);
    }

    public async Task<UnitDto> UpdateUnitAsync(int id, UnitRequest request, CancellationToken ct)
    {
        var unit = await FindUnitAsync(id, ct);
        await SaveUnitAsync(unit, request, ct);
        return ToDto(unit);
    }

    public async Task DeleteUnitAsync(int id, CancellationToken ct)
    {
        var unit = await FindUnitAsync(id, ct);
        if (await db.Products.AnyAsync(p => p.UnitId == id, ct))
            throw new ConflictException("A product uses this unit, so it cannot be deleted.");
        db.Units.Remove(unit);
        await db.SaveChangesAsync(ct);
    }

    private async Task SaveUnitAsync(Unit unit, UnitRequest request, CancellationToken ct)
    {
        var (name, abbreviation) = (request.Name.Trim(), request.Abbreviation.Trim());
        if (await db.Units.AnyAsync(u => u.UnitId != unit.UnitId && u.Name == name, ct))
            throw new BusinessRuleException("A unit with this name already exists.", nameof(request.Name));
        if (await db.Units.AnyAsync(u => u.UnitId != unit.UnitId && u.Abbreviation == abbreviation, ct))
            throw new BusinessRuleException("A unit with this abbreviation already exists.", nameof(request.Abbreviation));
        unit.Name = name;
        unit.Abbreviation = abbreviation;
        if (unit.UnitId == 0) db.Units.Add(unit);
        await db.SaveChangesAsync(ct);
    }

    private async Task<Unit> FindUnitAsync(int id, CancellationToken ct) =>
        await db.Units.FindAsync([id], ct) ?? throw new NotFoundException("Unit not found.");

    private static UnitDto ToDto(Unit u) => new(u.UnitId, u.Name, u.Abbreviation);
}
