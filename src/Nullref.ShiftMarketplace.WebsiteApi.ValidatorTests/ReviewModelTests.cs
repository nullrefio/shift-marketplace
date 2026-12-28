using Nullref.ShiftMarketplace.Domain.Types;
using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Audit.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Compliance.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Consent.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Earnings.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.FavoriteFacility.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Swap.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.CredentialDocument.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.CredentialExpiry.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Onboarding.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Facility.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.ShiftMessage.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.SignOff.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Escalation.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.FloatPool.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Message.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Recommendation.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.SmsInbound.Models;

namespace Nullref.ShiftMarketplace.WebsiteApi.ValidatorTests;

public class ReviewModelTests
{
    private static List<ValidationResult> Check(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    [Fact]
    public void AComplianceRange_NeedsAnEndOnOrAfterTheStart_AndAtMostAYear()
    {
        Assert.Empty(Check(new ComplianceExportFilterModel { From = new LocalDate(2026, 10, 1), To = new LocalDate(2026, 10, 31) }));
        Assert.Contains(Check(new ComplianceExportFilterModel { From = new LocalDate(2026, 10, 5), To = new LocalDate(2026, 10, 1) }), x => x.MemberNames.Contains(nameof(ComplianceExportFilterModel.To)));
        Assert.Contains(Check(new ComplianceExportFilterModel { From = new LocalDate(2025, 1, 1), To = new LocalDate(2026, 10, 1) }), x => x.MemberNames.Contains(nameof(ComplianceExportFilterModel.To)));
        Assert.Empty(Check(new ComplianceExportFilterModel { From = new LocalDate(2026, 1, 1), To = new LocalDate(2026, 12, 31) }));
    }

    [Fact]
    public void AnAuditFilter_AllowsNoDates_ButNotAnEndBeforeTheStart()
    {
        Assert.Empty(Check(new AuditFilterModel()));
        Assert.Contains(Check(new AuditFilterModel { From = new LocalDate(2026, 10, 5), To = new LocalDate(2026, 10, 1) }), x => x.MemberNames.Contains(nameof(AuditFilterModel.To)));
    }

    [Fact]
    public void AnAuditFilter_LimitsTheTextAndTheEntityType()
    {
        Assert.Contains(Check(new AuditFilterModel { Text = new string('x', 81) }), x => x.MemberNames.Contains(nameof(AuditFilterModel.Text)));
        Assert.Contains(Check(new AuditFilterModel { EntityType = new string('x', 61) }), x => x.MemberNames.Contains(nameof(AuditFilterModel.EntityType)));
    }

    [Fact]
    public void AMessageTemplate_NeedsText_AndKeepsToTheColumnLimits()
    {
        Assert.Empty(Check(new SaveMessageTemplateModel { Subject = "Hello", BodyText = "Hi {{firstName}}" }));
        Assert.Contains(Check(new SaveMessageTemplateModel { BodyText = "  " }), x => x.MemberNames.Contains(nameof(SaveMessageTemplateModel.BodyText)));
        Assert.Contains(Check(new SaveMessageTemplateModel { BodyText = new string('x', 2001) }), x => x.MemberNames.Contains(nameof(SaveMessageTemplateModel.BodyText)));
        Assert.Contains(Check(new SaveMessageTemplateModel { Subject = new string('x', 301), BodyText = "Hi" }), x => x.MemberNames.Contains(nameof(SaveMessageTemplateModel.Subject)));
        Assert.Contains(Check(new SaveMessageTemplateModel { BodyText = "Hi", BodyHtml = new string('x', 10001) }), x => x.MemberNames.Contains(nameof(SaveMessageTemplateModel.BodyHtml)));
    }

    [Fact]
    public void TextConsent_NeedsANumberAndTheWording_OnlyWhenTurningOn()
    {
        Assert.Empty(Check(new SaveSmsConsentModel { OptIn = false }));
        Assert.Empty(Check(new SaveSmsConsentModel { OptIn = true, Phone = "(212) 555-0124", DisclosureVersion = "sms-2026-10" }));
        Assert.Contains(Check(new SaveSmsConsentModel { OptIn = true, Phone = "12", DisclosureVersion = "sms-2026-10" }), x => x.MemberNames.Contains(nameof(SaveSmsConsentModel.Phone)));
        Assert.Contains(Check(new SaveSmsConsentModel { OptIn = true, Phone = "(212) 555-0124" }), x => x.MemberNames.Contains(nameof(SaveSmsConsentModel.DisclosureVersion)));
        Assert.Contains(Check(new SaveSmsConsentModel { OptIn = true, Phone = new string('1', 41), DisclosureVersion = "v" }), x => x.MemberNames.Contains(nameof(SaveSmsConsentModel.Phone)));
    }

    [Fact]
    public void AnInboundText_NeedsASender_AndAMessageId_AndKeepsToTheColumnLimits()
    {
        Assert.Empty(Check(new CreateInboundSmsModel { From = "+12125550124", To = "+12125550100", Body = "YES", MessageId = "m1" }));
        Assert.Empty(Check(new CreateInboundSmsModel { From = "+12125550124", To = "+12125550100", Body = "", MessageId = "m1" })); // an empty text is still a text
        Assert.Contains(Check(new CreateInboundSmsModel { To = "+1", Body = "YES", MessageId = "m1" }), x => x.MemberNames.Contains(nameof(CreateInboundSmsModel.From)));
        Assert.Contains(Check(new CreateInboundSmsModel { From = "+1", To = "+1", Body = "YES" }), x => x.MemberNames.Contains(nameof(CreateInboundSmsModel.MessageId)));
        Assert.Contains(Check(new CreateInboundSmsModel { From = "+1", To = "+1", Body = new string('x', 1601), MessageId = "m1" }), x => x.MemberNames.Contains(nameof(CreateInboundSmsModel.Body)));
    }

    private static SaveEscalationStepModel Step(EscalationActionConstants action, int? after = 0, int? before = null, decimal amount = 0)
        => new() { Action = action, MinutesAfterPost = after, MinutesBeforeStart = before, Amount = amount };

    [Fact]
    public void AnEscalationPlan_NeedsDistinctSteps_EachWithATrigger_AndAnAmountWhereItMatters()
    {
        Assert.Empty(Check(new SaveEscalationPolicyModel { IsEnabled = true, IncentiveCap = 150, Steps = [Step(EscalationActionConstants.Favorites), Step(EscalationActionConstants.AddIncentive, null, 720, 50)] }));
        Assert.Contains(Check(new SaveEscalationPolicyModel { Steps = [Step(EscalationActionConstants.Favorites), Step(EscalationActionConstants.Favorites, 5)] }), x => x.MemberNames.Contains(nameof(SaveEscalationPolicyModel.Steps)));
        Assert.Contains(Check(new SaveEscalationPolicyModel { Steps = [Step(EscalationActionConstants.Unknown)] }), x => x.MemberNames.Contains(nameof(SaveEscalationPolicyModel.Steps)));
        Assert.Contains(Check(new SaveEscalationPolicyModel { Steps = [Step(EscalationActionConstants.Agency, null, null)] }), x => x.MemberNames.Contains(nameof(SaveEscalationPolicyModel.Steps)));
        Assert.Contains(Check(new SaveEscalationPolicyModel { Steps = [Step(EscalationActionConstants.AddIncentive, 10, null, 0)] }), x => x.MemberNames.Contains(nameof(SaveEscalationPolicyModel.Steps)));
        Assert.Contains(Check(new SaveEscalationPolicyModel { Steps = [Step(EscalationActionConstants.WidenRadius, 10, null, 250)] }), x => x.MemberNames.Contains(nameof(SaveEscalationPolicyModel.Steps)));
        Assert.Contains(Check(new SaveEscalationPolicyModel { IsEnabled = true, Steps = [] }), x => x.MemberNames.Contains(nameof(SaveEscalationPolicyModel.Steps)));
        Assert.Contains(Check(new SaveEscalationPolicyModel { IncentiveCap = 5000 }), x => x.MemberNames.Contains(nameof(SaveEscalationPolicyModel.IncentiveCap)));
        Assert.Contains(Check(new SaveEscalationPolicyModel { Steps = Enumerable.Range(0, 11).Select(_ => Step(EscalationActionConstants.Favorites)).ToList() }), x => x.MemberNames.Contains(nameof(SaveEscalationPolicyModel.Steps)));
        Assert.Contains(Check(new SaveEscalationStepModel { Action = EscalationActionConstants.Agency, MinutesAfterPost = -1 }), x => x.MemberNames.Contains(nameof(SaveEscalationStepModel.MinutesAfterPost)));
    }

    [Fact]
    public void AFloatPoolMember_NeedsAnEmail_AndTheWaitStaysWithinADay()
    {
        Assert.Empty(Check(new AddFloatPoolMemberModel { Email = "a@example.com" }));
        Assert.Contains(Check(new AddFloatPoolMemberModel { Email = " " }), x => x.MemberNames.Contains(nameof(AddFloatPoolMemberModel.Email)));
        Assert.Empty(Check(new SaveFloatPoolSettingsModel { FirstMinutes = 0 }));
        Assert.Contains(Check(new SaveFloatPoolSettingsModel { FirstMinutes = 1441 }), x => x.MemberNames.Contains(nameof(SaveFloatPoolSettingsModel.FirstMinutes)));
        Assert.Contains(Check(new SaveFloatPoolSettingsModel { FirstMinutes = -1 }), x => x.MemberNames.Contains(nameof(SaveFloatPoolSettingsModel.FirstMinutes)));
    }

    [Fact]
    public void ARecommendationRequest_NeedsAKnownDiscipline()
    {
        Assert.Empty(Check(new RecommendationFilterModel { Discipline = DisciplineConstants.RegisteredNurse, Start = new LocalDateTime(2026, 10, 20, 7, 0) }));
        Assert.Contains(Check(new RecommendationFilterModel { Discipline = (DisciplineConstants)999, Start = new LocalDateTime(2026, 10, 20, 7, 0) }), x => x.MemberNames.Contains(nameof(RecommendationFilterModel.Discipline)));
    }

    [Fact]
    public void AnInstantPayRequest_ListsEachShiftOnce()
    {
        var id = Guid.NewGuid();
        Assert.Empty(Check(new RequestPayAdvanceModel()));
        Assert.Empty(Check(new RequestPayAdvanceModel { BookingIds = [id, Guid.NewGuid()] }));
        Assert.Contains(Check(new RequestPayAdvanceModel { BookingIds = [id, id] }), x => x.MemberNames.Contains(nameof(RequestPayAdvanceModel.BookingIds)));
        Assert.Contains(Check(new RequestPayAdvanceModel { BookingIds = Enumerable.Range(0, 61).Select(_ => Guid.NewGuid()).ToList() }), x => x.MemberNames.Contains(nameof(RequestPayAdvanceModel.BookingIds)));
    }

    [Fact]
    public void AFavouriteFacility_NeedsAFacility()
    {
        Assert.Empty(Check(new AddFavoriteFacilityModel { FacilityId = Guid.NewGuid() }));
        Assert.Contains(Check(new AddFavoriteFacilityModel()), x => x.MemberNames.Contains(nameof(AddFavoriteFacilityModel.FacilityId)));
    }

    [Fact]
    public void ASwapNote_IsShort()
    {
        Assert.Empty(Check(new OpenSwapModel()));
        Assert.Empty(Check(new OpenSwapModel { Note = "Family event" }));
        Assert.Contains(Check(new OpenSwapModel { Note = new string('x', 501) }), x => x.MemberNames.Contains(nameof(OpenSwapModel.Note)));
    }

    [Fact]
    public void ACredentialUpload_NeedsItsDetails_AndAFile()
    {
        var ok = new CreateCredentialDocumentModel { CredentialType = CredentialTypeConstants.Certification, Certification = CertificationConstants.Bls, ExpiresOn = new LocalDate(2027, 1, 1), FileName = "bls.pdf", ContentBase64 = "JVBERi0=" };
        Assert.Empty(Check(ok));
        Assert.Contains(Check(new CreateCredentialDocumentModel { CredentialType = CredentialTypeConstants.Unknown, FileName = "a.pdf", ContentBase64 = "JVBERi0=" }), x => x.MemberNames.Contains(nameof(CreateCredentialDocumentModel.CredentialType)));
        Assert.Contains(Check(new CreateCredentialDocumentModel { CredentialType = CredentialTypeConstants.Certification, ExpiresOn = new LocalDate(2027, 1, 1), FileName = "a.pdf", ContentBase64 = "JVBERi0=" }), x => x.MemberNames.Contains(nameof(CreateCredentialDocumentModel.Certification)));
        Assert.Contains(Check(new CreateCredentialDocumentModel { CredentialType = CredentialTypeConstants.StateLicense, Discipline = DisciplineConstants.RegisteredNurse, State = "T", ExpiresOn = new LocalDate(2027, 1, 1), FileName = "a.pdf", ContentBase64 = "JVBERi0=" }), x => x.MemberNames.Contains(nameof(CreateCredentialDocumentModel.State)));
        Assert.Contains(Check(new CreateCredentialDocumentModel { CredentialType = CredentialTypeConstants.Certification, Certification = CertificationConstants.Bls, FileName = "a.pdf", ContentBase64 = "JVBERi0=" }), x => x.MemberNames.Contains(nameof(CreateCredentialDocumentModel.ExpiresOn)));
        Assert.Contains(Check(new CreateCredentialDocumentModel { CredentialType = CredentialTypeConstants.Certification, Certification = CertificationConstants.Bls, ExpiresOn = new LocalDate(2027, 1, 1), FileName = "a.pdf" }), x => x.MemberNames.Contains(nameof(CreateCredentialDocumentModel.ContentBase64)));
    }

    [Fact]
    public void ARejection_NeedsAReason()
    {
        Assert.Empty(Check(new SaveCredentialRejectionModel { Reason = "Blurry" }));
        Assert.Contains(Check(new SaveCredentialRejectionModel { Reason = " " }), x => x.MemberNames.Contains(nameof(SaveCredentialRejectionModel.Reason)));
        Assert.Contains(Check(new SaveCredentialRejectionModel { Reason = new string('x', 501) }), x => x.MemberNames.Contains(nameof(SaveCredentialRejectionModel.Reason)));
    }

    [Theory]
    [InlineData(30, true)]
    [InlineData(60, true)]
    [InlineData(90, true)]
    [InlineData(45, false)]
    [InlineData(120, false)]
    public void TheExpiryRadar_LooksAhead30_60Or90Days(int days, bool valid)
        => Assert.Equal(valid, Check(new CredentialExpiryFilterModel { Days = days }).Count == 0);

    [Fact]
    public void TheOnboardingProfile_NeedsAPhone_APostalCode_AndARealState()
    {
        var ok = new SaveOnboardingProfileModel { Phone = "214-555-0188", HomePostalCode = "75201", HomeState = "TX", Discipline = DisciplineConstants.RegisteredNurse, TravelRadiusMiles = 30 };
        Assert.Empty(Check(ok));
        Assert.Contains(Check(new SaveOnboardingProfileModel { Phone = "abc", HomePostalCode = "75201", HomeState = "TX", Discipline = DisciplineConstants.RegisteredNurse }), x => x.MemberNames.Contains(nameof(SaveOnboardingProfileModel.Phone)));
        Assert.Contains(Check(new SaveOnboardingProfileModel { Phone = "214-555-0188", HomePostalCode = "75", HomeState = "TX", Discipline = DisciplineConstants.RegisteredNurse }), x => x.MemberNames.Contains(nameof(SaveOnboardingProfileModel.HomePostalCode)));
        Assert.Contains(Check(new SaveOnboardingProfileModel { Phone = "214-555-0188", HomePostalCode = "75201", HomeState = "ZZ", Discipline = DisciplineConstants.RegisteredNurse }), x => x.MemberNames.Contains(nameof(SaveOnboardingProfileModel.HomeState)));
        Assert.Contains(Check(new SaveOnboardingProfileModel { Phone = "214-555-0188", HomePostalCode = "75201", HomeState = "TX", Discipline = DisciplineConstants.Unknown }), x => x.MemberNames.Contains(nameof(SaveOnboardingProfileModel.Discipline)));
        Assert.Contains(Check(new SaveOnboardingProfileModel { Phone = "214-555-0188", HomePostalCode = "75201", HomeState = "TX", Discipline = DisciplineConstants.RegisteredNurse, TravelRadiusMiles = 2 }), x => x.MemberNames.Contains(nameof(SaveOnboardingProfileModel.TravelRadiusMiles)));
    }

    [Fact]
    public void AShiftMessage_NeedsText_AndIsShort()
    {
        Assert.Empty(Check(new CreateShiftMessageModel { Body = "Which entrance?" }));
        Assert.Contains(Check(new CreateShiftMessageModel { Body = "  " }), x => x.MemberNames.Contains(nameof(CreateShiftMessageModel.Body)));
        Assert.Contains(Check(new CreateShiftMessageModel { Body = new string('x', 1001) }), x => x.MemberNames.Contains(nameof(CreateShiftMessageModel.Body)));
    }

    [Fact]
    public void ArrivalDetails_AreOptional_AndHaveLimits()
    {
        Assert.Empty(Check(new SaveFacilityUnitModel { Name = "ICU", UnitType = UnitTypeConstants.Icu }));
        Assert.Empty(Check(new SaveFacilityUnitModel { Name = "ICU", UnitType = UnitTypeConstants.Icu, ArrivalInstructions = "North entrance", ParkingNotes = "Garage B", ReportToName = "Dana Kim", ReportToPhone = "(312) 555-0100" }));
        Assert.Contains(Check(new SaveFacilityUnitModel { Name = "ICU", UnitType = UnitTypeConstants.Icu, ArrivalInstructions = new string('x', 501) }), x => x.MemberNames.Contains(nameof(SaveFacilityUnitModel.ArrivalInstructions)));
        Assert.Contains(Check(new SaveFacilityUnitModel { Name = "ICU", UnitType = UnitTypeConstants.Icu, ParkingNotes = new string('x', 301) }), x => x.MemberNames.Contains(nameof(SaveFacilityUnitModel.ParkingNotes)));
        Assert.Contains(Check(new SaveFacilityUnitModel { Name = "ICU", UnitType = UnitTypeConstants.Icu, ReportToPhone = new string('1', 41) }), x => x.MemberNames.Contains(nameof(SaveFacilityUnitModel.ReportToPhone)));
    }

    [Fact]
    public void ACheckPoint_IsOptional_ButNeverHalfAPlace()
    {
        Assert.Empty(Check(new SaveCheckPointModel()));
        Assert.Empty(Check(new SaveCheckPointModel { Latitude = 32.78, Longitude = -96.8, AcceptOutside = true }));
        Assert.Contains(Check(new SaveCheckPointModel { Latitude = 32.78 }), x => x.MemberNames.Contains(nameof(SaveCheckPointModel.Latitude)));
        Assert.Contains(Check(new SaveCheckPointModel { Latitude = 91, Longitude = 0 }), x => x.MemberNames.Contains(nameof(SaveCheckPointModel.Latitude)));
        Assert.Contains(Check(new SaveCheckPointModel { Latitude = 0, Longitude = 181 }), x => x.MemberNames.Contains(nameof(SaveCheckPointModel.Longitude)));
    }

    [Fact]
    public void ASignOff_IsPlainApproval_OrAnAdjustmentWithAReason()
    {
        var start = new LocalDateTime(2026, 10, 20, 7, 0);
        Assert.Empty(Check(new SaveSignOffModel()));
        Assert.Empty(Check(new SaveSignOffModel { Start = start, End = start.PlusHours(10), Note = "Sent home early" }));
        Assert.Contains(Check(new SaveSignOffModel { Start = start }), x => x.MemberNames.Contains(nameof(SaveSignOffModel.Start)));
        Assert.Contains(Check(new SaveSignOffModel { Start = start, End = start.PlusHours(10) }), x => x.MemberNames.Contains(nameof(SaveSignOffModel.Note)));
        Assert.Contains(Check(new SaveSignOffModel { Start = start, End = start, Note = "x" }), x => x.MemberNames.Contains(nameof(SaveSignOffModel.End)));
        Assert.Contains(Check(new SaveSignOffModel { Start = start, End = start.PlusHours(25), Note = "x" }), x => x.MemberNames.Contains(nameof(SaveSignOffModel.End)));
        Assert.Contains(Check(new SaveSignOffModel { Note = new string('x', 501) }), x => x.MemberNames.Contains(nameof(SaveSignOffModel.Note)));
    }

    [Fact]
    public void AFacilityGeofence_HasSaneBounds()
    {
        var ok = new SaveFacilityModel { Name = "A", TimeZoneId = "America/Chicago", State = "TX", GeofenceRadiusMeters = 400 };
        Assert.DoesNotContain(Check(ok), x => x.MemberNames.Contains(nameof(SaveFacilityModel.GeofenceRadiusMeters)));
        Assert.Contains(Check(new SaveFacilityModel { Name = "A", TimeZoneId = "America/Chicago", State = "TX", GeofenceRadiusMeters = 10 }), x => x.MemberNames.Contains(nameof(SaveFacilityModel.GeofenceRadiusMeters)));
        Assert.Contains(Check(new SaveFacilityModel { Name = "A", TimeZoneId = "America/Chicago", State = "TX", GeofenceRadiusMeters = 6000 }), x => x.MemberNames.Contains(nameof(SaveFacilityModel.GeofenceRadiusMeters)));
    }
}
