using System.Net;
using System.Net.Http.Json;
using Nullref.Common.Testing;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Auth.Models;
using Nullref.ShiftMarketplace.Domain.Types;
using Nullref.ShiftMarketplace.WebsiteApi.Controllers;
using Nullref.ShiftMarketplace.WebsiteApi.Models;

namespace Nullref.ShiftMarketplace.WebsiteApi.Tests;

public class AuthControllerIT : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public AuthControllerIT(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private static string Url(string path) => $"/api/v1/{AuthController.ControllerMainPath}/{path}";

    [Fact]
    public async Task Me_WithoutToken_Is401()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync(Url(AuthController.MePath));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_WithGarbageToken_Is401()
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", "not-a-token");

        var response = await client.GetAsync(Url(AuthController.MePath));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_ThenMe_ReturnsTheAccountAndItsPermissions()
    {
        var (_, user) = await _factory.CreateClientFor(UserRoleConstants.Scheduler);
        using var anonymous = _factory.CreateClient();

        var login = await anonymous.PostAsJsonAsync(Url(AuthController.LoginPath), new LoginModel { Email = user.Email, Password = CustomWebApplicationFactory.Password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var token = await login.Content.ReadFromJsonAsync<TokenResultModelDto>();
        Assert.False(string.IsNullOrEmpty(token?.AccessToken));

        anonymous.DefaultRequestHeaders.Authorization = new("Bearer", token!.AccessToken);
        var me = await anonymous.GetAsync(Url(AuthController.MePath));

        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        var body = await me.Content.ReadAsStringAsync();
        Assert.Contains("\"ShiftPost\"", body);            // enums travel as names
        Assert.DoesNotContain("\"UserManage\"", body);     // a Scheduler cannot administer accounts
    }

    [Fact]
    public async Task Login_WithWrongPassword_Is401_AndUnknownEmailLooksTheSame()
    {
        var (_, user) = await _factory.CreateClientFor(UserRoleConstants.Viewer);
        using var client = _factory.CreateClient();

        var wrong = await client.PostAsJsonAsync(Url(AuthController.LoginPath), new LoginModel { Email = user.Email, Password = "Wrong-password-9" });
        var unknown = await client.PostAsJsonAsync(Url(AuthController.LoginPath), new LoginModel { Email = "nobody@example.com", Password = "Wrong-password-9" });

        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknown.StatusCode);
        var a = await wrong.Content.ReadFromJsonAsync<ErrorMessageResponseModel>();
        var b = await unknown.Content.ReadFromJsonAsync<ErrorMessageResponseModel>();
        Assert.Equal(a!.Title, b!.Title);
        Assert.Equal(a.Detail, b.Detail);
    }

    [Fact]
    public async Task Login_IsRateLimited()
    {
        using var factory = new CustomWebApplicationFactory(new() { ["RateLimit:LoginPerMinute"] = "3" });
        using var client = factory.CreateClient();
        var body = new LoginModel { Email = "nobody@example.com", Password = "Wrong-password-9" };

        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 5; i++)
            statuses.Add((await client.PostAsJsonAsync(Url(AuthController.LoginPath), body)).StatusCode);

        Assert.Equal(3, statuses.Count(x => x == HttpStatusCode.Unauthorized));
        Assert.Equal(2, statuses.Count(x => x == HttpStatusCode.TooManyRequests));
    }

    [Fact]
    public async Task Clinician_CannotListUsers_Is403()
    {
        var (client, _) = await _factory.CreateClientFor(UserRoleConstants.Clinician);

        var response = await client.GetAsync($"/api/v1/{UserController.ControllerMainPath}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Responses_CarrySecurityHeaders_AndAreNotCached()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync(Url(AuthController.MePath));

        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("no-store", response.Headers.GetValues("Cache-Control").Single());
    }

    // The wire shape of TokenResultModel, whose properties have internal setters.
    private sealed record TokenResultModelDto(string AccessToken);
}
