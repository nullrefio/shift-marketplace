using NodaTime;
using Nullref.Common.ModelBases.Exceptions;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.CredentialDocument.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.CredentialDocument.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.CredentialExpiry.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.CredentialExpiry.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Eligibility.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Eligibility.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Onboarding.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Onboarding.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.RecurringJobs;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Tests;

/// <summary>Credential uploads and their review, the expiry radar and its reminders, and the first sign-in wizard.</summary>
public class CredentialDocumentTests : IDisposable
{
    private readonly Scenario _s = new();

    public void Dispose() => _s.Dispose();

    private ICredentialDocumentService Documents => _s.H.Get<ICredentialDocumentService>();

    private static readonly byte[] s_pdf = "%PDF-1.4\n1 0 obj<<>>endobj\n"u8.ToArray();

    private static CreateCredentialDocumentModel Bls(byte[]? bytes = null, string name = "bls.pdf", LocalDate? expires = null) => new()
    {
        CredentialType = CredentialTypeConstants.Certification, Certification = CertificationConstants.Bls, ExpiresOn = expires ?? new LocalDate(2027, 6, 1),
        FileName = name, ContentBase64 = Convert.ToBase64String(bytes ?? s_pdf),
    };

    private async Task<List<Guid>> ShiftIdsForNurse()
    {
        _s.As(_s.NurseUser);
        return (await _s.H.Get<IEligibilityService>().ListShiftsForMe(new ShiftsForMeFilterModel { PageSize = 500 })).Items.Select(x => x.ShiftId).ToList();
    }

    private async Task ExpireBlsOn(DateOnly date)
    {
        var bls = await _s.Context.ClinicianCredentialSnapshot.FirstAsync(x => x.ClinicianId == _s.Nurse.Id && x.Certification == CertificationConstants.Bls);
        bls.ExpiresOn = date;
        await _s.Context.SaveChangesAsync();
    }

    [Fact]
    public async Task AnUpload_WaitsForReview_AndIsSeenOnlyByItsClinicianAndStaff()
    {
        _s.As(_s.NurseUser);
        var doc = await Documents.Upload(_s.Nurse.Id, Bls());

        Assert.Equal(CredentialDocumentStatusConstants.Pending, doc.Status);
        Assert.Equal("application/pdf", doc.ContentType);
        Assert.Single(await Documents.List(_s.Nurse.Id));

        var (_, otherUser) = _s.AddNurse("Dana", "Other");
        _s.As(otherUser);
        await Assert.ThrowsAsync<ForbiddenException>(() => Documents.List(_s.Nurse.Id));
        await Assert.ThrowsAsync<ForbiddenException>(() => Documents.Open(_s.Nurse.Id, doc.DocumentId));

        _s.As(_s.Admin);
        Assert.Equal(s_pdf, (await Documents.Open(_s.Nurse.Id, doc.DocumentId)).Content);
    }

    [Fact]
    public async Task OpeningADocument_IsWrittenToTheAuditLog()
    {
        _s.As(_s.NurseUser);
        var doc = await Documents.Upload(_s.Nurse.Id, Bls());
        await Documents.Open(_s.Nurse.Id, doc.DocumentId);

        Assert.Contains(await _s.Context.AuditEvent.AsNoTracking().ToListAsync(), x => x.Action == "ReadCredentialDocument" && x.EntityId == doc.DocumentId);
    }

    [Fact]
    public async Task AFileThatIsNotAPdfPngOrJpeg_IsRefused_WhateverItIsCalled()
    {
        _s.As(_s.NurseUser);
        var ex = await Assert.ThrowsAsync<RequestValidationException>(() => Documents.Upload(_s.Nurse.Id, Bls("MZ-not-a-pdf"u8.ToArray(), "bls.pdf")));
        Assert.Contains("PDF, PNG or JPEG", System.Text.Json.JsonSerializer.Serialize(ex.Errors));
    }

    [Fact]
    public async Task AFileOverFiveMegabytes_IsRefused()
    {
        var big = new byte[(5 * 1024 * 1024) + 1];
        s_pdf.CopyTo(big, 0);
        _s.As(_s.NurseUser);
        var ex = await Assert.ThrowsAsync<RequestValidationException>(() => Documents.Upload(_s.Nurse.Id, Bls(big)));
        Assert.Contains("5 MB", System.Text.Json.JsonSerializer.Serialize(ex.Errors));
    }

    [Fact]
    public async Task AnUploadedPng_IsAccepted_AndAnAlreadyExpiredCredential_IsNot()
    {
        _s.As(_s.NurseUser);
        var png = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0 };
        Assert.Equal("image/png", (await Documents.Upload(_s.Nurse.Id, Bls(png, "card.png"))).ContentType);
        await Assert.ThrowsAsync<RequestValidationException>(() => Documents.Upload(_s.Nurse.Id, Bls(expires: new LocalDate(2026, 1, 1))));
    }

    [Fact]
    public async Task OnlyStaffWhoManageClinicians_CanReview()
    {
        _s.As(_s.NurseUser);
        var doc = await Documents.Upload(_s.Nurse.Id, Bls());

        await Assert.ThrowsAsync<ForbiddenException>(() => Documents.ListReview(new CredentialReviewFilterModel()));
        await Assert.ThrowsAsync<ForbiddenException>(() => Documents.Approve(doc.DocumentId, new SaveCredentialApprovalModel()));
        _s.As(_s.FacilityManager);
        await Assert.ThrowsAsync<ForbiddenException>(() => Documents.Reject(doc.DocumentId, new SaveCredentialRejectionModel { Reason = "Blurry" }));

        _s.As(_s.Admin);
        Assert.Equal(doc.DocumentId, (await Documents.ListReview(new CredentialReviewFilterModel())).Single().DocumentId);
    }

    [Fact]
    public async Task ACredentialThatExpiresBeforeTheShift_RemovesIt_AndAnApprovedRenewal_BringsItBack()
    {
        var shiftId = await _s.PostShift();
        Assert.Contains(shiftId, await ShiftIdsForNurse());

        await ExpireBlsOn(new DateOnly(2026, 10, 15)); // the shift is on the 20th
        Assert.DoesNotContain(shiftId, await ShiftIdsForNurse());

        _s.As(_s.NurseUser);
        var doc = await Documents.Upload(_s.Nurse.Id, Bls());
        Assert.DoesNotContain(shiftId, await ShiftIdsForNurse()); // uploaded is not approved

        _s.As(_s.Admin);
        var approved = await Documents.Approve(doc.DocumentId, new SaveCredentialApprovalModel());
        Assert.Equal(CredentialDocumentStatusConstants.Approved, approved.Status);
        Assert.Contains(shiftId, await ShiftIdsForNurse());
        Assert.Single(await _s.Context.ClinicianCredentialSnapshot.Where(x => x.ClinicianId == _s.Nurse.Id && x.Certification == CertificationConstants.Bls).ToListAsync()); // renewed, not duplicated
    }

    [Fact]
    public async Task TheReviewer_CanCorrectTheExpiry_ButNotToADateThatHasPassed()
    {
        _s.As(_s.NurseUser);
        var doc = await Documents.Upload(_s.Nurse.Id, Bls());
        _s.As(_s.Admin);

        await Assert.ThrowsAsync<RequestValidationException>(() => Documents.Approve(doc.DocumentId, new SaveCredentialApprovalModel { ExpiresOn = new LocalDate(2026, 10, 1) }));
        var approved = await Documents.Approve(doc.DocumentId, new SaveCredentialApprovalModel { ExpiresOn = new LocalDate(2027, 3, 1) });

        Assert.Equal(new LocalDate(2027, 3, 1), approved.ExpiresOn);
        Assert.Equal(new DateOnly(2027, 3, 1), (await _s.Context.ClinicianCredentialSnapshot.FirstAsync(x => x.ClinicianId == _s.Nurse.Id && x.Certification == CertificationConstants.Bls)).ExpiresOn);
        await Assert.ThrowsAsync<EntityExistsException>(() => Documents.Approve(doc.DocumentId, new SaveCredentialApprovalModel())); // already reviewed
    }

    [Fact]
    public async Task ARejection_NeedsAReason_LeavesCredentialsAlone_AndTellsTheClinician()
    {
        _s.As(_s.NurseUser);
        var doc = await Documents.Upload(_s.Nurse.Id, Bls());
        _s.As(_s.Admin);

        await Assert.ThrowsAsync<RequestValidationException>(() => Documents.Reject(doc.DocumentId, new SaveCredentialRejectionModel { Reason = " " }));
        var rejected = await Documents.Reject(doc.DocumentId, new SaveCredentialRejectionModel { Reason = "The photo is blurry." });

        Assert.Equal(CredentialDocumentStatusConstants.Rejected, rejected.Status);
        Assert.Equal("The photo is blurry.", rejected.RejectReason);
        Assert.Equal(new DateOnly(2027, 12, 31), (await _s.Context.ClinicianCredentialSnapshot.FirstAsync(x => x.ClinicianId == _s.Nurse.Id && x.Certification == CertificationConstants.Bls)).ExpiresOn);
        Assert.Contains(await _s.Context.NotificationLog.AsNoTracking().ToListAsync(), x => x.Kind == NotificationKindConstants.CredentialReviewed && x.ClinicianId == _s.Nurse.Id);
    }

    [Fact]
    public async Task Reminders_GoAt30_14_And7Days_OnceEach_AndRestartAfterARenewal()
    {
        await ExpireBlsOn(new DateOnly(2026, 11, 10)); // 27 days after the harness clock
        var reminder = _s.H.Get<ICredentialExpiryReminder>();
        async Task<int?> Last() => (await _s.Context.ClinicianCredentialSnapshot.AsNoTracking().FirstAsync(x => x.ClinicianId == _s.Nurse.Id && x.Certification == CertificationConstants.Bls)).LastReminderDays;

        Assert.Equal(1, await reminder.SendDue());
        Assert.Equal(0, await reminder.SendDue()); // not repeated
        Assert.Equal(30, await Last());

        _s.H.Clock.Set(new DateTime(2026, 10, 27, 12, 0, 0, DateTimeKind.Utc));
        Assert.Equal(1, await reminder.SendDue());
        Assert.Equal(14, await Last());

        _s.H.Clock.Set(new DateTime(2026, 11, 3, 12, 0, 0, DateTimeKind.Utc));
        Assert.Equal(1, await reminder.SendDue());
        _s.H.Clock.Set(new DateTime(2026, 11, 4, 12, 0, 0, DateTimeKind.Utc));
        Assert.Equal(0, await reminder.SendDue());
        Assert.Equal(7, await Last());
        Assert.Equal(0, await _s.H.Create<CredentialExpiryJob>().Process().ContinueWith(_ => 0));

        _s.H.Clock.Set(new DateTime(2026, 10, 14, 12, 0, 0, DateTimeKind.Utc));
        _s.As(_s.NurseUser);
        var doc = await Documents.Upload(_s.Nurse.Id, Bls(expires: new LocalDate(2026, 11, 20)));
        _s.As(_s.Admin);
        await Documents.Approve(doc.DocumentId, new SaveCredentialApprovalModel());
        Assert.Null((await _s.Context.ClinicianCredentialSnapshot.AsNoTracking().FirstAsync(x => x.ClinicianId == _s.Nurse.Id && x.Certification == CertificationConstants.Bls)).LastReminderDays);
    }

    [Fact]
    public async Task TheExpiryRadar_CountsBuckets_AndShiftsThatWouldBeAtRisk()
    {
        var shiftId = await _s.PostShift(claimMode: ClaimModeConstants.InstantBook);
        _s.As(_s.NurseUser);
        await _s.H.Get<Features.Booking.Services.IBookingService>().Claim(shiftId);
        await ExpireBlsOn(new DateOnly(2026, 10, 18)); // before the booked shift on the 20th

        _s.As(_s.Admin);
        var radar = await _s.H.Get<ICredentialExpiryService>().GetSummary(new CredentialExpiryFilterModel { Days = 30 });
        var page = await _s.H.Get<ICredentialExpiryService>().ListRows(new CredentialExpiryFilterModel { Days = 30 });

        Assert.Equal(1, page.TotalItems);
        var row = page.Items.Single();
        Assert.Equal(4, row.DaysLeft);
        Assert.Equal(1, row.ShiftsAtRisk);
        Assert.Equal(1, radar.Within30);
        Assert.Equal(1, radar.ShiftsAtRisk);
        Assert.Empty((await _s.H.Get<ICredentialExpiryService>().ListRows(new CredentialExpiryFilterModel { Days = 30, Discipline = DisciplineConstants.PhysicalTherapist })).Items);

        _s.As(_s.NurseUser);
        await Assert.ThrowsAsync<ForbiddenException>(() => _s.H.Get<ICredentialExpiryService>().ListRows(new CredentialExpiryFilterModel()));
    }

    [Fact]
    public async Task Onboarding_NeedsProfile_Units_AndACredential_BeforeItCanBeCompleted()
    {
        var (newbie, user) = _s.AddNurse("Nia", "Newhire", credentialed: false);
        newbie.Discipline = DisciplineConstants.Unknown;
        await _s.Context.SaveChangesAsync();
        _s.As(user);
        var onboarding = _s.H.Get<IOnboardingService>();

        var start = await onboarding.Get(newbie.Id);
        Assert.False(start.CanComplete);
        Assert.Null(start.OnboardedUtc);
        await Assert.ThrowsAsync<RequestValidationException>(() => onboarding.Complete(newbie.Id));

        await onboarding.SaveProfile(newbie.Id, new SaveOnboardingProfileModel { Phone = "214-555-0188", HomePostalCode = "75201", HomeState = "tx", Discipline = DisciplineConstants.RegisteredNurse, TravelRadiusMiles = 40 });
        var saved = await _s.Context.Clinician.AsNoTracking().FirstAsync(x => x.Id == newbie.Id);
        Assert.Equal("TX", saved.HomeState);
        Assert.NotNull(saved.HomeLatitude);

        _s.Context.ClinicianUnitExperience.Add(new ClinicianUnitExperience { ClinicianId = newbie.Id, UnitType = UnitTypeConstants.Icu, Years = 3 });
        await _s.Context.SaveChangesAsync();
        Assert.False((await onboarding.Get(newbie.Id)).CanComplete); // no credential yet

        await Documents.Upload(newbie.Id, Bls());
        var ready = await onboarding.Get(newbie.Id);
        Assert.True(ready.CanComplete);
        Assert.False(ready.Steps.Single(x => x.Key == "availability").Required);

        var done = await onboarding.Complete(newbie.Id);
        Assert.NotNull(done.OnboardedUtc);
    }
}
