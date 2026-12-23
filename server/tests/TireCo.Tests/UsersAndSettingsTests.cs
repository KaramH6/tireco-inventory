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

    [Fact]
    public async Task Admin_cannot_change_own_role_but_can_change_another_users()
    {
        var admin = await factory.ClientAsync(ApiFactory.Admin);
        var me = await admin.GetJson<CurrentUser>("/api/auth/me");
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutJson($"/api/users/{me.UserId}", new UpdateUserRequest("Me", 3))).StatusCode);

        var other = await admin.PostJson("/api/users", new CreateUserRequest("Other", "o" + Guid.NewGuid().ToString("N")[..10], 3, "Long-Enough-1")).Read<UserDto>();
        Assert.Equal(2, (await admin.PutJson($"/api/users/{other.UserId}", new UpdateUserRequest("Other", 2)).Read<UserDto>()).RoleId);
    }

    [Fact]
    public async Task Deactivated_user_loses_access_with_the_token_they_already_hold()
    {
        var admin = await factory.ClientAsync(ApiFactory.Admin);
        var storekeeper = await factory.ClientAsync(ApiFactory.Storekeeper);
        var me = await storekeeper.GetJson<CurrentUser>("/api/auth/me");

        await admin.PostAsync($"/api/users/{me.UserId}/deactivate", null);
        Assert.Equal(HttpStatusCode.Unauthorized, (await storekeeper.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Changed_role_ends_the_token_that_still_carries_the_old_role()
    {
        var admin = await factory.ClientAsync(ApiFactory.Admin);
        var manager = await factory.ClientAsync(ApiFactory.Manager);
        var me = await manager.GetJson<CurrentUser>("/api/auth/me");

        await admin.PutJson($"/api/users/{me.UserId}", new UpdateUserRequest("Test User", ApiFactory.Storekeeper)).Read<UserDto>();
        Assert.Equal(HttpStatusCode.Unauthorized, (await manager.GetAsync("/api/reports/low-stock")).StatusCode);
    }

    [Fact]
    public async Task Username_is_saved_without_surrounding_spaces()
    {
        var admin = await factory.ClientAsync(ApiFactory.Admin);
        var username = "s" + Guid.NewGuid().ToString("N")[..10];
        var user = await admin.PostJson("/api/users", new CreateUserRequest("New", $" {username} ", 3, "Long-Enough-1")).Read<UserDto>();
        Assert.Equal(username, user.Username);
    }

    [Fact]
    public async Task Minimum_password_length_cannot_go_below_eight()
    {
        var admin = await factory.ClientAsync(ApiFactory.Admin);
        var settings = await admin.GetJson<SettingsDto>("/api/settings");
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutJson("/api/settings", settings with { PasswordMinLength = 7 })).StatusCode);
    }

    [Fact]
    public async Task Admin_unlocks_an_account_and_a_reset_password_replaces_the_old_one()
    {
        var admin = await factory.ClientAsync(ApiFactory.Admin);
        var username = "l" + Guid.NewGuid().ToString("N")[..10];
        var user = await admin.PostJson("/api/users", new CreateUserRequest("Lina", username, 3, "Long-Enough-1")).Read<UserDto>();
        var anonymous = factory.CreateClient();
        async Task<HttpStatusCode> Login(string password) =>
            (await anonymous.PostJson("/api/auth/login", new LoginRequest(username, password))).StatusCode;

        for (var i = 0; i < 5; i++) await Login("nope");   // LockoutLimit seed = 5
        Assert.Equal(HttpStatusCode.Forbidden, await Login("Long-Enough-1"));
        await admin.PostAsync($"/api/users/{user.UserId}/unlock", null).Read<UserDto>();
        Assert.Equal(HttpStatusCode.OK, await Login("Long-Enough-1"));

        await admin.PostJson($"/api/users/{user.UserId}/reset-password", new ResetPasswordRequest("Even-Longer-2"));
        Assert.Equal(HttpStatusCode.Unauthorized, await Login("Long-Enough-1"));
        Assert.Equal(HttpStatusCode.OK, await Login("Even-Longer-2"));
    }
}
