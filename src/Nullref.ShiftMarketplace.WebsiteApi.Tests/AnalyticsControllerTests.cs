using System.Net;
using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Nullref.ShiftMarketplace.Domain.Types;
using Nullref.ShiftMarketplace.WebsiteApi.Controllers;
using Nullref.ShiftMarketplace.WebsiteApi.Security;

namespace Nullref.ShiftMarketplace.WebsiteApi.Tests;

/// <summary>The 403 side of the analytics endpoints (the 401 side is <see cref="AnalyticsControllerIT"/>): a role without the permission never gets in.</summary>
public class AnalyticsControllerTests : IClassFixture<CustomWebApplicationFactory>
{
    private const string Query = "?From=2026-10-01&To=2026-10-31";

    private readonly CustomWebApplicationFactory _factory;

    public AnalyticsControllerTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    public static IEnumerable<object[]> Actions()
        => ControllerITBase<AnalyticsController>.ActionsOf(typeof(AnalyticsController)).Select(m => new object[] { m.Name });

    private static string Url(string actionName)
    {
        var action = ControllerITBase<AnalyticsController>.ActionsOf(typeof(AnalyticsController)).Single(m => m.Name == actionName);
        return ControllerITBase<AnalyticsController>.Route(action).Url + Query;
    }

    [Theory]
    [MemberData(nameof(Actions))]
    public async Task AClinician_Is403(string actionName)
    {
        var (client, _) = await _factory.CreateClientFor(UserRoleConstants.Clinician);

        var response = await client.GetAsync(Url(actionName));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(Actions))]
    public async Task AnAdmin_Gets200(string actionName)
    {
        var (client, _) = await _factory.CreateClientFor(UserRoleConstants.Admin);

        var response = await client.GetAsync(Url(actionName));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task APeriodThatEndsBeforeItStarts_Is4xx_NotA500()
    {
        var (client, _) = await _factory.CreateClientFor(UserRoleConstants.Admin);

        var response = await client.GetAsync("/api/v1/analytics/financials?From=2026-10-31&To=2026-10-01");

        Assert.True((int)response.StatusCode is >= 400 and < 500, $"was {(int)response.StatusCode}");
    }

    [Fact]
    public async Task EveryAnalyticsAction_IsGuardedByAnalyticsView()
    {
        foreach (var action in ControllerITBase<AnalyticsController>.ActionsOf(typeof(AnalyticsController)))
        {
            var permission = action.GetCustomAttributes().OfType<HasPermissionAttribute>().SingleOrDefault();
            Assert.True(permission is not null && permission.Permissions.SequenceEqual([PermissionConstants.AnalyticsView]), $"{action.Name} must require AnalyticsView");
        }

        await Task.CompletedTask;
    }
}
