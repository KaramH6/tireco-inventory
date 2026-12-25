using System.Net;
using System.Net.Http.Json;
using TireCo.Core.Dtos;

namespace TireCo.Tests;

public class AuthTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient client = factory.CreateClient();

    private Task<HttpResponseMessage> Login(string username, string password) =>
        client.PostAsJsonAsync("/api/auth/login", new LoginRequest(username, password));

    private async Task<string> ProblemTitle(HttpResponseMessage r) =>
        (await r.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>()).GetProperty("detail").GetString()!;

    [Fact]
    public async Task Me_without_token_is_401() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);

    [Fact]
    public async Task Login_returns_token_that_opens_me()
    {
        var response = await Login(await factory.CreateUserAsync(), ApiFactory.Password);
        var auth = (await response.Content.ReadFromJsonAsync<AuthResponse>())!;

        var me = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        me.Headers.Authorization = new("Bearer", auth.Token);
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(me)).StatusCode);
        Assert.Equal("Storekeeper", auth.User.Role);
    }

    [Fact]
    public async Task Wrong_password_and_unknown_user_give_the_same_message()
    {
        var wrongPassword = await Login(await factory.CreateUserAsync(), "nope");
        var unknownUser = await Login("nobody-" + Guid.NewGuid(), "nope");

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownUser.StatusCode);
        Assert.Equal(await ProblemTitle(wrongPassword), await ProblemTitle(unknownUser));
    }

    [Fact]
    public async Task Account_locks_after_the_limit_and_refuses_the_right_password()
    {
        var username = await factory.CreateUserAsync();
        for (var i = 0; i < 5; i++) await Login(username, "nope");   // LockoutLimit seed = 5

        var response = await Login(username, ApiFactory.Password);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains("locked", await ProblemTitle(response));
    }

    [Fact]
    public async Task Inactive_user_is_refused()
    {
        var response = await Login(await factory.CreateUserAsync(isActive: false), ApiFactory.Password);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Change_password_enforces_minimum_length()
    {
        var auth = (await (await Login(await factory.CreateUserAsync(), ApiFactory.Password)).Content.ReadFromJsonAsync<AuthResponse>())!;
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/change-password")
        {
            Content = JsonContent.Create(new ChangePasswordRequest(ApiFactory.Password, "short")),
        };
        request.Headers.Authorization = new("Bearer", auth.Token);

        Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(request)).StatusCode);
    }

    [Fact]
    public async Task Wrong_passwords_sent_at_the_same_moment_all_count()
    {
        var username = await factory.CreateUserAsync();
        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => Login(username, "nope")));
        Assert.Equal(HttpStatusCode.Forbidden, (await Login(username, ApiFactory.Password)).StatusCode);
    }
}
