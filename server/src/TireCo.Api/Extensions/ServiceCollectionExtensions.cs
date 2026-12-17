using Microsoft.AspNetCore.Identity;
using TireCo.Api.Auth;
using TireCo.Core.Entities;
using TireCo.Core.Interfaces;
using TireCo.Core.Services;
using TireCo.Infrastructure.Data;

namespace TireCo.Api.Extensions;

public static class ServiceCollectionExtensions
{
    // Each Wave 1 feature adds one line here.
    public static IServiceCollection AddTireCoServices(this IServiceCollection services, JwtSettings jwt)
    {
        services.AddSingleton(jwt);
        services.AddSingleton<ITokenIssuer, JwtTokenIssuer>();
        services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddScoped<IDataAccess>(sp => sp.GetRequiredService<TireCoDbContext>());

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<ISettingsService, SettingsService>();
        services.AddScoped<ICatalogueService, CatalogueService>();
        services.AddScoped<IStockMovementService, StockMovementService>();
        services.AddScoped<IVehicleJobService, VehicleJobService>();
        services.AddScoped<IReportService, ReportService>();
        return services;
    }
}
