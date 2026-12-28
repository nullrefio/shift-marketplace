using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Mvc;
using System.Reflection;
using Nullref.ShiftMarketplace.Domain.Types;
using Nullref.ShiftMarketplace.WebsiteApi.Controllers;
using Nullref.ShiftMarketplace.WebsiteApi.Security;

namespace Nullref.ShiftMarketplace.WebsiteApi.Tests;

/// <summary>The 403 side of the audit, compliance and business review endpoints (the 401 side is the *ControllerIT classes).</summary>
public class ReviewControllerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public ReviewControllerTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private static string Url<T>(string actionName) where T : ControllerBase
    {
        var action = ControllerITBase<T>.ActionsOf(typeof(T)).Single(m => m.Name == actionName);
        return ControllerITBase<T>.Route(action).Url;
    }

    [Theory]
    [InlineData(UserRoleConstants.FacilityManager)]
    [InlineData(UserRoleConstants.FacilityScheduler)]
    [InlineData(UserRoleConstants.Scheduler)]
    [InlineData(UserRoleConstants.Viewer)]
    [InlineData(UserRoleConstants.Clinician)]
    public async Task OnlyAdminsAndAccountManagers_ReadOrExportTheAuditLog(UserRoleConstants role)
    {
        var (client, _) = await _factory.CreateClientFor(role);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(Url<AuditController>(nameof(AuditController.GetEvents)))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(Url<AuditController>(nameof(AuditController.GetFileEvents)))).StatusCode);
    }

    [Theory]
    [InlineData(UserRoleConstants.FacilityScheduler)]
    [InlineData(UserRoleConstants.Scheduler)]
    [InlineData(UserRoleConstants.Viewer)]
    [InlineData(UserRoleConstants.Clinician)]
    public async Task OnlyAdminsAccountManagersAndFacilityManagers_ExportCompliance(UserRoleConstants role)
    {
        var (client, _) = await _factory.CreateClientFor(role);
        var range = "?from=2026-10-01&to=2026-10-31";
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(Url<ComplianceController>(nameof(ComplianceController.GetFacilityCompliance)) + range)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(Url<ComplianceController>(nameof(ComplianceController.GetFileCompliance)) + range)).StatusCode);
    }

    [Theory]
    [InlineData(UserRoleConstants.Scheduler)]
    [InlineData(UserRoleConstants.Clinician)]
    public async Task SchedulersAndClinicians_CannotOpenTheBusinessReview(UserRoleConstants role)
    {
        var (client, _) = await _factory.CreateClientFor(role);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(Url<BusinessReviewController>(nameof(BusinessReviewController.GetBusinessReview)))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(Url<BusinessReviewController>(nameof(BusinessReviewController.GetFileBusinessReview)))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync(Url<BusinessReviewController>(nameof(BusinessReviewController.ExecuteBusinessReviewEmail)), null)).StatusCode);
    }

    [Fact]
    public async Task AFacilityManager_PassesTheGate_ForTheirBusinessReviewAndComplianceExport()
    {
        var (client, _) = await _factory.CreateClientFor(UserRoleConstants.FacilityManager);
        var review = await client.GetAsync(Url<BusinessReviewController>(nameof(BusinessReviewController.GetBusinessReview)));
        var compliance = await client.GetAsync(Url<ComplianceController>(nameof(ComplianceController.GetFacilityCompliance)) + "?from=2026-10-01&to=2026-10-31");

        Assert.NotEqual(HttpStatusCode.Forbidden, review.StatusCode);       // the random facility id is a 404 behind the gate
        Assert.NotEqual(HttpStatusCode.Forbidden, compliance.StatusCode);
    }

    [Fact]
    public void EveryNewAction_DeclaresAPermission()
    {
        foreach (var type in new[] { typeof(AuditController), typeof(ComplianceController), typeof(BusinessReviewController) })
            foreach (var action in ControllerITBase<AuditController>.ActionsOf(type))
                Assert.NotNull(action.GetCustomAttribute<HasPermissionAttribute>());
    }

    [Theory]
    [InlineData(UserRoleConstants.Scheduler)]
    [InlineData(UserRoleConstants.AccountManager)]
    [InlineData(UserRoleConstants.Viewer)]
    [InlineData(UserRoleConstants.FacilityManager)]
    [InlineData(UserRoleConstants.FacilityScheduler)]
    [InlineData(UserRoleConstants.Clinician)]
    public async Task OnlyAdmins_EditMessageTemplates(UserRoleConstants role)
    {
        var (client, _) = await _factory.CreateClientFor(role);
        var body = new StringContent("{\"bodyText\":\"Hi\"}", System.Text.Encoding.UTF8, "application/json");
        var one = "/ShiftOffered/Sms";
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(Url<MessageTemplateController>(nameof(MessageTemplateController.GetMessageTemplates)))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsync("/api/v1/message-template" + one, body)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.DeleteAsync("/api/v1/message-template" + one)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync("/api/v1/message-template" + one + "/preview", body)).StatusCode);
    }

    [Theory]
    [InlineData(UserRoleConstants.FacilityManager)]
    [InlineData(UserRoleConstants.FacilityScheduler)]
    [InlineData(UserRoleConstants.Clinician)]
    public async Task FacilityUsersAndClinicians_CannotReadTheStaffMessageLog(UserRoleConstants role)
    {
        var (client, _) = await _factory.CreateClientFor(role);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/api/v1/outbox/{Guid.NewGuid()}")).StatusCode);
    }

    [Theory]
    [InlineData(UserRoleConstants.FacilityManager)]
    [InlineData(UserRoleConstants.FacilityScheduler)]
    public async Task FacilityUsers_CannotReadACliniciansMessages(UserRoleConstants role)
    {
        var (client, _) = await _factory.CreateClientFor(role);
        var clinician = Guid.NewGuid();
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/api/v1/clinician/{clinician}/message")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/api/v1/clinician/{clinician}/message/{Guid.NewGuid()}")).StatusCode);
    }

    [Fact]
    public async Task AClinician_CannotReadAnotherClinciansMessages()
    {
        var (client, _) = await _factory.CreateClientFor(UserRoleConstants.Clinician);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/api/v1/clinician/{Guid.NewGuid()}/message")).StatusCode);
    }

    [Theory]
    [InlineData(UserRoleConstants.FacilityManager)]
    [InlineData(UserRoleConstants.FacilityScheduler)]
    public async Task FacilityUsers_CannotReadTextConsent(UserRoleConstants role)
    {
        var (client, _) = await _factory.CreateClientFor(role);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/api/v1/clinician/{Guid.NewGuid()}/sms-consent")).StatusCode);
    }

    [Theory]
    [InlineData(UserRoleConstants.Admin)]
    [InlineData(UserRoleConstants.AccountManager)]
    [InlineData(UserRoleConstants.Scheduler)]
    [InlineData(UserRoleConstants.Viewer)]
    [InlineData(UserRoleConstants.FacilityManager)]
    [InlineData(UserRoleConstants.FacilityScheduler)]
    [InlineData(UserRoleConstants.Clinician)]
    public async Task NoOneButTheClinician_SetsTheirOwnTextConsent(UserRoleConstants role)
    {
        // Staff can read consent but never set it; a clinician can set only their own (the random id is nobody's).
        var (client, _) = await _factory.CreateClientFor(role);
        var body = new StringContent("{\"optIn\":false}", System.Text.Encoding.UTF8, "application/json");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsync($"/api/v1/clinician/{Guid.NewGuid()}/sms-consent", body)).StatusCode);
    }

    [Fact]
    public void TheSmsWebhook_IsTheOnlyPublicAction_AndIsRateLimited()
    {
        var action = ControllerITBase<SmsInboundController>.ActionsOf(typeof(SmsInboundController)).Single();
        Assert.True(ControllerITBase<SmsInboundController>.IsAnonymous(action));
        Assert.NotNull(action.GetCustomAttribute<Microsoft.AspNetCore.RateLimiting.EnableRateLimitingAttribute>());
        Assert.NotNull(action.GetCustomAttribute<Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute>());
    }

    [Fact]
    public async Task TheSmsWebhook_RefusesAPostWithoutTheSecret_OrWithTheWrongOne()
    {
        using var client = _factory.CreateClient();
        const string payload = "{\"from\":\"+12125550199\",\"to\":\"+12125550100\",\"body\":\"YES\",\"messageId\":\"m-1\"}";

        StringContent Body() => new(payload, System.Text.Encoding.UTF8, "application/json");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync("/api/v1/sms/inbound", Body())).StatusCode);

        using var wrong = new HttpRequestMessage(HttpMethod.Post, "/api/v1/sms/inbound") { Content = Body() };
        wrong.Headers.Add("X-Sms-Secret", "not-the-secret");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(wrong)).StatusCode);
    }

    [Fact]
    public async Task TheSmsWebhook_AcceptsTheSecret_AndAnUnknownNumberIsOnlyLogged()
    {
        using var client = _factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/sms/inbound")
        {
            Content = new StringContent("{\"from\":\"+12125550199\",\"to\":\"+12125550100\",\"body\":\"YES\",\"messageId\":\"m-" + Guid.NewGuid().ToString("N") + "\"}", System.Text.Encoding.UTF8, "application/json"),
        };
        request.Headers.Add("X-Sms-Secret", _factory.Services.GetRequiredService<Nullref.ShiftMarketplace.WebsiteApi.Startup.SmsSettings>().InboundSecret);

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var text = await response.Content.ReadAsStringAsync();
        Assert.Contains("Unknown number", text);
    }

    [Theory]
    [InlineData(UserRoleConstants.Viewer)]
    [InlineData(UserRoleConstants.FacilityManager)]
    [InlineData(UserRoleConstants.FacilityScheduler)]
    [InlineData(UserRoleConstants.Clinician)]
    public async Task OnlyStaffWithPhonePreview_OpenAPhone(UserRoleConstants role)
    {
        // The factory turns the demo switch off, so the service refuses everyone without the permission.
        var (client, _) = await _factory.CreateClientFor(role);
        var body = new StringContent("{\"body\":\"YES\"}", System.Text.Encoding.UTF8, "application/json");
        var clinician = Guid.NewGuid();
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/phone")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/api/v1/phone/{clinician}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync($"/api/v1/phone/{clinician}/reply", body)).StatusCode);
    }

    [Theory]
    [InlineData(UserRoleConstants.Scheduler)]
    [InlineData(UserRoleConstants.AccountManager)]
    [InlineData(UserRoleConstants.Viewer)]
    [InlineData(UserRoleConstants.FacilityScheduler)]
    [InlineData(UserRoleConstants.Clinician)]
    public async Task OnlyAdminsAndFacilityManagers_ReadOrChangeAnEscalationPlan(UserRoleConstants role)
    {
        var (client, _) = await _factory.CreateClientFor(role);
        var url = ControllerITBase<EscalationController>.Route(typeof(EscalationController).GetMethod(nameof(EscalationController.GetEscalation))!).Url;
        var body = new StringContent("{\"isEnabled\":false,\"incentiveCap\":0,\"steps\":[]}", System.Text.Encoding.UTF8, "application/json");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsync(url, body)).StatusCode);
    }

    [Fact]
    public async Task AClinician_CannotOpenAShiftsEscalationTimeline()
    {
        var (client, _) = await _factory.CreateClientFor(UserRoleConstants.Clinician);
        var url = ControllerITBase<ShiftEscalationController>.Route(typeof(ShiftEscalationController).GetMethod(nameof(ShiftEscalationController.GetShiftEscalation))!).Url;
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task AnAdmin_GetsA404ForAnUnknownFacilityOrShift()
    {
        var (client, _) = await _factory.CreateClientFor(UserRoleConstants.Admin);
        foreach (var url in new[]
        {
            ControllerITBase<EscalationController>.Route(typeof(EscalationController).GetMethod(nameof(EscalationController.GetEscalation))!).Url,
            ControllerITBase<ShiftEscalationController>.Route(typeof(ShiftEscalationController).GetMethod(nameof(ShiftEscalationController.GetShiftEscalation))!).Url,
        })
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(url)).StatusCode);
    }

    [Theory]
    [InlineData(UserRoleConstants.Scheduler)]
    [InlineData(UserRoleConstants.AccountManager)]
    [InlineData(UserRoleConstants.Viewer)]
    [InlineData(UserRoleConstants.FacilityScheduler)]
    [InlineData(UserRoleConstants.Clinician)]
    public async Task OnlyAdminsAndFacilityManagers_ManageAFloatPool(UserRoleConstants role)
    {
        var (client, _) = await _factory.CreateClientFor(role);
        var url = ControllerITBase<FloatPoolController>.Route(typeof(FloatPoolController).GetMethod(nameof(FloatPoolController.GetFloatPool))!).Url;
        var body = new StringContent("{\"email\":\"a@example.com\",\"homeUnitIds\":[]}", System.Text.Encoding.UTF8, "application/json");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync(url + "/member", body)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.DeleteAsync(url + $"/member/{Guid.NewGuid()}")).StatusCode);
    }

    [Fact]
    public async Task AnAdmin_GetsA404ForAnUnknownFloatPoolFacility()
    {
        var (client, _) = await _factory.CreateClientFor(UserRoleConstants.Admin);
        var url = ControllerITBase<FloatPoolController>.Route(typeof(FloatPoolController).GetMethod(nameof(FloatPoolController.GetFloatPool))!).Url;
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(url)).StatusCode);
    }

    [Theory]
    [InlineData(UserRoleConstants.Viewer)]
    [InlineData(UserRoleConstants.Clinician)]
    public async Task OnlyThoseWhoPost_AskForARecommendedIncentive(UserRoleConstants role)
    {
        var (client, _) = await _factory.CreateClientFor(role);
        var url = ControllerITBase<RecommendationController>.Route(typeof(RecommendationController).GetMethod(nameof(RecommendationController.GetIncentiveRecommendation))!).Url;
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(url + "?discipline=RegisteredNurse&start=2026-10-20T07:00:00")).StatusCode);
    }

    [Fact]
    public async Task AnAdmin_GetsA404ForARecommendationOnAnUnknownFacility()
    {
        var (client, _) = await _factory.CreateClientFor(UserRoleConstants.Admin);
        var url = ControllerITBase<RecommendationController>.Route(typeof(RecommendationController).GetMethod(nameof(RecommendationController.GetIncentiveRecommendation))!).Url;
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(url + "?discipline=RegisteredNurse&start=2026-10-20T07:00:00")).StatusCode);
    }

    [Theory]
    [InlineData(UserRoleConstants.Viewer)]
    [InlineData(UserRoleConstants.Clinician)]
    public async Task OnlyThoseWhoPost_SeeAFacilitysForecast(UserRoleConstants role)
    {
        var (client, _) = await _factory.CreateClientFor(role);
        var url = ControllerITBase<ForecastController>.Route(typeof(ForecastController).GetMethod(nameof(ForecastController.GetForecast))!).Url;
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task AnAdmin_GetsA404ForAnUnknownForecastFacility()
    {
        var (client, _) = await _factory.CreateClientFor(UserRoleConstants.Admin);
        var url = ControllerITBase<ForecastController>.Route(typeof(ForecastController).GetMethod(nameof(ForecastController.GetForecast))!).Url;
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(url)).StatusCode);
    }

    [Theory]
    [InlineData(UserRoleConstants.FacilityManager)]
    [InlineData(UserRoleConstants.Clinician)]
    public async Task TheAgencyForecast_IsForAgencyStaffOnly(UserRoleConstants role)
    {
        var (client, _) = await _factory.CreateClientFor(role);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/analytics/forecast")).StatusCode);
    }

    [Fact]
    public async Task AnAdmin_ReadsTheAgencyForecast()
    {
        var (client, _) = await _factory.CreateClientFor(UserRoleConstants.Admin);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/analytics/forecast")).StatusCode);
    }

    [Theory]
    [InlineData(UserRoleConstants.FacilityManager)]
    [InlineData(UserRoleConstants.FacilityScheduler)]
    [InlineData(UserRoleConstants.Viewer)]
    public async Task FacilityUsersAndViewers_CannotTakeInstantPay(UserRoleConstants role)
    {
        var (client, _) = await _factory.CreateClientFor(role);
        var url = ControllerITBase<ClinicianEarningsController>.Route(typeof(ClinicianEarningsController).GetMethod(nameof(ClinicianEarningsController.GetEarnings))!).Url;
        var body = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync(url + "/advance", body)).StatusCode);
    }

    [Fact]
    public async Task AClinician_CannotReadAnotherClinciansEarnings()
    {
        var (client, _) = await _factory.CreateClientFor(UserRoleConstants.Clinician);
        var url = ControllerITBase<ClinicianEarningsController>.Route(typeof(ClinicianEarningsController).GetMethod(nameof(ClinicianEarningsController.GetEarnings))!).Url;
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(url)).StatusCode);
    }

    [Theory]
    [InlineData(UserRoleConstants.Clinician)]
    [InlineData(UserRoleConstants.Viewer)]
    public async Task ClinicianAndViewers_CannotApproveOrDeclineSwaps(UserRoleConstants role)
    {
        var (client, _) = await _factory.CreateClientFor(role);
        var body = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");
        var id = Guid.NewGuid();
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/swap/approvals")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync($"/api/v1/swap/{id}/approve", body)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync($"/api/v1/swap/{id}/decline", body)).StatusCode);
    }

    [Theory]
    [InlineData(UserRoleConstants.FacilityManager)]
    [InlineData(UserRoleConstants.Viewer)]
    public async Task FacilityUsersAndViewers_CannotOfferOrTakeShifts(UserRoleConstants role)
    {
        var (client, _) = await _factory.CreateClientFor(role);
        var body = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");
        var id = Guid.NewGuid();
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/swap")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync($"/api/v1/swap/booking/{id}", body)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync($"/api/v1/swap/{id}/take", body)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.DeleteAsync($"/api/v1/swap/{id}")).StatusCode);
    }

    [Theory]
    [InlineData(UserRoleConstants.Clinician)]
    [InlineData(UserRoleConstants.Viewer)]
    public async Task ClinicianAndViewers_CannotReviewCredentialUploads(UserRoleConstants role)
    {
        var (client, _) = await _factory.CreateClientFor(role);
        var body = new StringContent("{\"reason\":\"x\"}", System.Text.Encoding.UTF8, "application/json");
        var id = Guid.NewGuid();
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/credential-review")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync($"/api/v1/credential-review/{id}/approve", body)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync($"/api/v1/credential-review/{id}/reject", body)).StatusCode);
    }

    [Fact]
    public async Task AClinician_CannotSeeTheExpiryRadar_OrAnotherCliniciansDocumentsOrOnboarding()
    {
        var (client, _) = await _factory.CreateClientFor(UserRoleConstants.Clinician);
        var other = Guid.NewGuid();
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/credential-expiry")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/api/v1/clinician/{other}/credential-document")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/api/v1/clinician/{other}/credential-document/{Guid.NewGuid()}/file")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/api/v1/clinician/{other}/onboarding")).StatusCode);
    }

    [Fact]
    public async Task AViewer_CannotWriteInABookingThread_AndNobodyReadsAThreadThatIsNotTheirs()
    {
        var id = Guid.NewGuid();
        var body = new StringContent("{\"body\":\"Hello\"}", System.Text.Encoding.UTF8, "application/json");
        var (viewer, _) = await _factory.CreateClientFor(UserRoleConstants.Viewer);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsync($"/api/v1/booking/{id}/message", body)).StatusCode);

        foreach (var role in new[] { UserRoleConstants.Clinician, UserRoleConstants.FacilityManager, UserRoleConstants.Viewer })
        {
            var (client, _) = await _factory.CreateClientFor(role);
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/booking/{id}/message")).StatusCode);
        }
    }

    [Fact]
    public async Task AClinician_CannotChangeAnotherCliniciansFavouriteFacilities()
    {
        var (client, _) = await _factory.CreateClientFor(UserRoleConstants.Clinician);
        var other = Guid.NewGuid();
        var body = new StringContent($"{{\"facilityId\":\"{Guid.NewGuid()}\"}}", System.Text.Encoding.UTF8, "application/json");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/api/v1/clinician/{other}/favorite-facility")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync($"/api/v1/clinician/{other}/favorite-facility", body)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.DeleteAsync($"/api/v1/clinician/{other}/favorite-facility/{Guid.NewGuid()}")).StatusCode);
    }
}
