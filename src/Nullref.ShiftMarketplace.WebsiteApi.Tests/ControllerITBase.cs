using System.Net;
using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Nullref.ShiftMarketplace.Infrastructure;
using Nullref.ShiftMarketplace.WebsiteApi.Controllers;

namespace Nullref.ShiftMarketplace.WebsiteApi.Tests;

/// <summary>
/// The 401 test every controller needs (standards.md §25): each action of <typeparamref name="TController"/>, called with no
/// token, answers 401 (never 200, 403 or 500), whatever the route parameters and body are. The action list comes from
/// reflection, so a new action is covered the day it is added.
/// </summary>
public abstract class ControllerITBase<TController> : IClassFixture<CustomWebApplicationFactory>
    where TController : ControllerBase
{
    private readonly CustomWebApplicationFactory _factory;

    protected ControllerITBase(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    public static IEnumerable<object[]> SecuredActions()
        => ActionsOf(typeof(TController)).Where(m => !IsAnonymous(m)).Select(m => new object[] { m.Name });

    [Theory]
    [MemberData(nameof(SecuredActions))]
    public async Task Action_WithoutToken_Is401(string actionName)
    {
        // Arrange
        var action = ActionsOf(typeof(TController)).Single(m => m.Name == actionName);
        var (verb, url) = Route(action);
        using var client = _factory.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(verb), url);
        if (action.GetParameters().Any(x => typeof(Microsoft.AspNetCore.Http.IFormFile).IsAssignableFrom(x.ParameterType)))
            request.Content = new MultipartFormDataContent { { new ByteArrayContent([1, 2, 3]), "file", "receipt.png" } };
        else if (verb is "POST" or "PUT" or "PATCH")
            request.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public void TheControllerHasSecuredActionsToTest() => Assert.NotEmpty(SecuredActions());

    internal static IEnumerable<MethodInfo> ActionsOf(Type controller)
        => controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => m.GetCustomAttributes().OfType<HttpMethodAttribute>().Any());

    internal static bool IsAnonymous(MethodInfo m) => m.IsDefined(typeof(AllowAnonymousAttribute), true);

    /// <summary>The verb and a concrete URL: version 1, GUID segments filled with a random GUID, other segments with "x".</summary>
    internal static (string Verb, string Url) Route(MethodInfo action)
    {
        var http = action.GetCustomAttributes().OfType<HttpMethodAttribute>().First();
        var controller = action.DeclaringType!.GetCustomAttribute<RouteAttribute>()!.Template;
        var template = string.IsNullOrEmpty(http.Template) ? controller : $"{controller}/{http.Template}";
        var url = Regex.Replace(template, @"\{(?<name>[^}:?]+)(?::(?<constraint>[^}]+))?\}", match =>
            match.Groups["name"].Value == "version" ? "1"
            : match.Groups["constraint"].Value == "guid" ? Guid.NewGuid().ToString()
            : "x");
        return (http.HttpMethods.First(), "/" + url);
    }
}

public class FacilityControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<FacilityController>(factory);
public class RateCardControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<RateCardController>(factory);
public class FacilityPreferenceControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<FacilityPreferenceController>(factory);
public class ClinicianControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<ClinicianController>(factory);
public class ClinicianAvailabilityControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<ClinicianAvailabilityController>(factory);
public class ClinicianUnitExperienceControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<ClinicianUnitExperienceController>(factory);
public class ClinicianCredentialControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<ClinicianCredentialController>(factory);
public class ShiftControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<ShiftController>(factory);
public class ShiftBookingControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<ShiftBookingController>(factory);
public class BookingControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<BookingController>(factory);
public class RatingControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<RatingController>(factory);
public class EligibilityControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<EligibilityController>(factory);
public class ReportControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<ReportController>(factory);
public class AnalyticsControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<AnalyticsController>(factory);
public class ValueControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<ValueController>(factory);
public class AuditControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<AuditController>(factory);
public class ComplianceControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<ComplianceController>(factory);
public class BusinessReviewControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<BusinessReviewController>(factory);
public class MessageTemplateControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<MessageTemplateController>(factory);
public class OutboxControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<OutboxController>(factory);
public class ClinicianMessageControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<ClinicianMessageController>(factory);
public class ClinicianConsentControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<ClinicianConsentController>(factory);
public class EscalationControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<EscalationController>(factory);
public class ShiftEscalationControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<ShiftEscalationController>(factory);
public class FloatPoolControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<FloatPoolController>(factory);
public class ClinicianEarningsControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<ClinicianEarningsController>(factory);
public class SwapControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<SwapController>(factory);
public class ClinicianFavoriteFacilityControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<ClinicianFavoriteFacilityController>(factory);
public class ClinicianOnboardingControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<ClinicianOnboardingController>(factory);
public class ClinicianCredentialDocumentControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<ClinicianCredentialDocumentController>(factory);
public class CredentialReviewControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<CredentialReviewController>(factory);
public class CredentialExpiryControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<CredentialExpiryController>(factory);
public class BookingMessageControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<BookingMessageController>(factory);
public class SignOffControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<SignOffController>(factory);
public class ForecastControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<ForecastController>(factory);
public class RecommendationControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<RecommendationController>(factory);
public class PhoneControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<PhoneController>(factory);
public class ShortLinkControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<ShortLinkController>(factory);
public class UserControllerIT(CustomWebApplicationFactory factory) : ControllerITBase<UserController>(factory);

public class AnonymousEndpointsTests
{
    [Fact]
    public void OnlyLoginAndTheSmsWebhookAreAnonymous()
    {
        var anonymous = typeof(AppControllerBase).Assembly.GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract)
            .SelectMany(t => ControllerITBase<AuthController>.ActionsOf(t))
            .Where(ControllerITBase<AuthController>.IsAnonymous)
            .Select(m => $"{m.DeclaringType!.Name}.{m.Name}")
            .OrderBy(x => x)
            .ToList();

        Assert.Equal(["AuthController.ExecuteLogin", "SmsInboundController.ExecuteSmsInbound"], anonymous);
    }
}
