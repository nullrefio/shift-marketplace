using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using Nullref.ShiftMarketplace.Domain.Types;
using Nullref.ShiftMarketplace.WebsiteApi.Controllers;
using Nullref.ShiftMarketplace.WebsiteApi.Security;

namespace Nullref.ShiftMarketplace.WebsiteApi.Tests;

/// <summary>The 403 side of the value endpoints (the 401 side is <see cref="ValueControllerIT"/>): each action is gated on its own permission.</summary>
public class ValueControllerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public ValueControllerTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private static string Url(string actionName)
    {
        var action = ControllerITBase<ValueController>.ActionsOf(typeof(ValueController)).Single(m => m.Name == actionName);
        return ControllerITBase<ValueController>.Route(action).Url;
    }

    [Theory]
    [InlineData(nameof(ValueController.GetFacilityValue))]
    [InlineData(nameof(ValueController.GetBaselines))]
    public async Task AClinicianAndAScheduler_CannotRead_TheValueNumbers(string action)
    {
        foreach (var role in new[] { UserRoleConstants.Clinician, UserRoleConstants.Scheduler })
        {
            var (client, _) = await _factory.CreateClientFor(role);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(Url(action))).StatusCode);
        }
    }

    [Fact]
    public async Task AFacilityManager_CannotSetABaseline_ButIsAllowedPastTheGateForABudget()
    {
        var (client, _) = await _factory.CreateClientFor(UserRoleConstants.FacilityManager);
        var baseline = Url(nameof(ValueController.UpdateBaseline));
        var budget = Url(nameof(ValueController.UpdateBudget));

        var refused = await client.PutAsJsonAsync(baseline, new { discipline = "RegisteredNurse", effectiveFrom = "2026-01-01", hourlyCost = 120, label = "Agency rate" });
        var passed = await client.PutAsJsonAsync(budget, new { month = "2026-10-01", amount = 1000 });

        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        Assert.NotEqual(HttpStatusCode.Forbidden, passed.StatusCode);   // the random facility id is a 404 behind the gate
    }

    [Fact]
    public async Task ASchedulerAndAClinician_CannotSetABudget()
    {
        foreach (var role in new[] { UserRoleConstants.Clinician, UserRoleConstants.Scheduler, UserRoleConstants.Viewer })
        {
            var (client, _) = await _factory.CreateClientFor(role);
            var response = await client.PutAsJsonAsync(Url(nameof(ValueController.UpdateBudget)), new { month = "2026-10-01", amount = 1000 });
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }
    }

    [Fact]
    public void EveryValueAction_DeclaresAPermission()
    {
        foreach (var action in ControllerITBase<ValueController>.ActionsOf(typeof(ValueController)))
            Assert.NotNull(action.GetCustomAttribute<HasPermissionAttribute>());
    }
}
