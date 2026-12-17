using System.Net;
using TireCo.Core.Dtos;

namespace TireCo.Tests;

public class UsersAndSettingsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Storekeeper_and_manager_are_refused_on_admin_routes()
    {
        foreach (var role in new[] { ApiFactory.Storekeeper, ApiFactory.Manager })
        {
            var client = await factory.ClientAsync(role);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/users")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/roles")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/settings")).StatusCode);   // readable by anyone signed in
        }
    }

    [Fact]
    public async Task Admin_cannot_deactivate_own_account_but_can_deactivate_another()
    {
        var admin = await factory.ClientAsync(ApiFactory.Admin);
        var me = await admin.GetJson<CurrentUser>("/api/auth/me");
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"/api/users/{me.UserId}/deactivate", null)).StatusCode);

        var other = await admin.PostJson("/api/users", new CreateUserRequest("Other", "o" + Guid.NewGuid().ToString("N")[..10], 3, "Long-Enough-1")).Read<UserDto>();
        var deactivated = await (await admin.PostAsync($"/api/users/{other.UserId}/deactivate", null)).Read<UserDto>();
        Assert.False(deactivated.IsActive);
    }

    [Fact]
    public async Task Create_user_refuses_short_password_and_duplicate_username()
    {
        var admin = await factory.ClientAsync(ApiFactory.Admin);
        var username = "n" + Guid.NewGuid().ToString("N")[..10];

        var shortPassword = await admin.PostJson("/api/users", new CreateUserRequest("New", username, 3, "short"));
        Assert.Equal(HttpStatusCode.BadRequest, shortPassword.StatusCode);
        Assert.Contains("password", await shortPassword.ErrorFields());

        await admin.PostJson("/api/users", new CreateUserRequest("New", username, 3, "Long-Enough-1")).Read<UserDto>();
        var duplicate = await admin.PostJson("/api/users", new CreateUserRequest("New", username, 3, "Long-Enough-1"));
        Assert.Contains("username", await duplicate.ErrorFields());
    }

    [Fact]
    public async Task Admin_updates_settings_and_unit_in_use_cannot_be_deleted()
    {
        var admin = await factory.ClientAsync(ApiFactory.Admin);
        var settings = await admin.GetJson<SettingsDto>("/api/settings");
        await admin.PutJson("/api/settings", settings with { GarageName = "Renamed" }).Read<SettingsDto>();
        Assert.Equal("Renamed", (await admin.GetJson<SettingsDto>("/api/settings")).GarageName);

        await (await factory.ClientAsync(ApiFactory.Manager)).NewProduct();   // uses unit 1 (Piece)
        Assert.Equal(HttpStatusCode.Conflict, (await admin.DeleteAsync("/api/units/1")).StatusCode);

        var unit = await admin.PostJson("/api/units", new UnitRequest("Crate", "crt")).Read<UnitDto>();
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/units/{unit.UnitId}")).StatusCode);
    }
}
