using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using TireCo.Api.Auth;
using TireCo.Api.Extensions;
using TireCo.Core.Entities;
using TireCo.Infrastructure.Data;
using TireCo.Infrastructure.Data.Seed;

var builder = WebApplication.CreateBuilder(args);
var jwt = JwtSettings.From(builder.Configuration, builder.Environment);

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddDbContext<TireCoDbContext>(o => o.UseSqlServer(builder.Configuration.GetConnectionString("TireCo")));
builder.Services.AddTireCoServices(jwt);

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.MapInboundClaims = false; // keep "sub" and "role" as issued
    o.TokenValidationParameters = new()
    {
        ValidIssuer = jwt.Issuer, ValidAudience = jwt.Audience, IssuerSigningKey = jwt.SigningKey,
        RoleClaimType = "role", NameClaimType = "name", ClockSkew = TimeSpan.Zero,
    };
    // A deactivated user or a changed role must take effect at once, not when the token expires.
    o.Events = new()
    {
        OnTokenValidated = async ctx =>
        {
            var db = ctx.HttpContext.RequestServices.GetRequiredService<TireCoDbContext>();
            var id = ctx.Principal!.GetUserId();
            var role = ctx.Principal!.FindFirst("role")!.Value;
            if (!await db.Users.AnyAsync(u => u.UserId == id && u.IsActive && u.Role.RoleName == role, ctx.HttpContext.RequestAborted))
                ctx.Fail("User is inactive or has a new role.");
        },
    };
});
// Anything without an explicit [Authorize] or [AllowAnonymous] still requires a signed-in user.
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins("http://localhost:8081").AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddOpenApi(o => o.AddDocumentTransformer<BearerSchemeTransformer>());

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.MapScalarApiReference().AllowAnonymous();

    var demoPassword = app.Configuration["Seed:DemoPassword"];
    if (string.IsNullOrEmpty(demoPassword))
        app.Logger.LogWarning("Seed:DemoPassword is not set: demo users and data were not created.");
    else
    {
        using var scope = app.Services.CreateScope();
        await DevelopmentSeeder.SeedAsync(scope.ServiceProvider.GetRequiredService<TireCoDbContext>(),
            scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>(), demoPassword);
    }
}

app.MapGet("/api/health", async (TireCoDbContext db, CancellationToken ct) =>
        await db.Database.CanConnectAsync(ct) ? Results.Ok(new { status = "ok" }) : Results.Problem("Database unreachable", statusCode: 503))
    .AllowAnonymous();
app.MapControllers();

app.Run();

public partial class Program;   // lets the test project start the API
