using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.CredentialDocument.Utilities;

namespace Nullref.ShiftMarketplace.MockData;

public sealed partial class MockDataGenerator
{
    private const string NewHireEmail = "casey.newhire@example.com";

    /// <summary>A small, valid PDF, so a document opened from the demo really is one.</summary>
    private static byte[] SamplePdf(string title)
        => System.Text.Encoding.ASCII.GetBytes($"%PDF-1.4\n1 0 obj<</Type/Catalog/Pages 2 0 R>>endobj\n2 0 obj<</Type/Pages/Kids[3 0 R]/Count 1>>endobj\n3 0 obj<</Type/Page/Parent 2 0 R/MediaBox[0 0 300 120]/Contents 4 0 R/Resources<</Font<</F1 5 0 R>>>>>>endobj\n4 0 obj<</Length 60>>stream\nBT /F1 14 Tf 20 60 Td ({title}) Tj ET\nendstream\nendobj\n5 0 obj<</Type/Font/Subtype/Type1/BaseFont/Helvetica>>endobj\ntrailer<</Root 1 0 R>>\n%%EOF\n");

    /// <summary>
    /// Onboarding and credential review. Every clinician is already set up, except one new hire who lands on the wizard.
    /// Clinicians whose certification is about to run out have uploaded the renewal (waiting for review), a few earlier uploads were approved and a
    /// couple were turned down with a reason, so every tab of the review screen has rows.
    /// </summary>
    private async Task SeedCredentialDocuments(DateTime now)
    {
        await _context.Clinician.ExecuteUpdateAsync(set => set.SetProperty(x => x.OnboardedTimestamp, now.AddDays(-30)));

        var hire = new AppUser { Email = NewHireEmail, DisplayName = "Casey Newhire", Role = UserRoleConstants.Clinician, PasswordHash = PasswordHasher.Hash(DemoPassword) };
        _context.AddItem(hire);
        _context.AddItem(new Clinician { AppUserId = hire.Id, FirstName = "Casey", LastName = "Newhire", Email = NewHireEmail, Discipline = DisciplineConstants.RegisteredNurse, TravelRadiusMiles = 25 });
        await _context.SaveChangesAsync();

        var todayDate = DateOnly.FromDateTime(now);

        // A few clinicians' BLS card runs out the day before a shift they are booked on, so the radar shows booked shifts at risk.
        var booked = await _context.Booking.AsNoTracking().Where(b => b.Status == BookingStatusConstants.Confirmed && b.WorkerSource == WorkerSourceConstants.Agency && b.Shift.StartTimestamp > now.AddDays(4))
            .OrderBy(b => b.Shift.StartTimestamp).Select(b => new { b.ClinicianId, b.Shift.StartTimestamp }).Take(300).ToListAsync();
        foreach (var upcoming in booked.GroupBy(b => b.ClinicianId).OrderBy(g => g.Key).Take(9))
        {
            var bls = await _context.ClinicianCredentialSnapshot.FirstOrDefaultAsync(x => x.ClinicianId == upcoming.Key && x.Certification == CertificationConstants.Bls);
            if (bls is null)
                continue;
            bls.ExpiresOn = DateOnly.FromDateTime(upcoming.First().StartTimestamp).AddDays(-1);
            bls.Status = CredentialStatusConstants.Current;
        }

        await _context.SaveChangesAsync();
        var expiring = await _context.ClinicianCredentialSnapshot.Include(x => x.Clinician)
            .Where(x => x.CredentialType == CredentialTypeConstants.Certification && x.Status == CredentialStatusConstants.Current && x.ExpiresOn > todayDate && x.ExpiresOn < todayDate.AddDays(60) && x.ClinicianId != _persona)
            .OrderBy(x => x.ClinicianId).ThenBy(x => x.Certification).Take(40).ToListAsync();
        var admin = await _context.AppUser.AsNoTracking().Where(x => x.Role == UserRoleConstants.Admin).Select(x => x.Id).FirstAsync();

        foreach (var (snapshot, index) in expiring.Select((s, i) => (s, i)))
        {
            var cert = snapshot.Certification!.Value.ToString().ToUpperInvariant();
            var uploaded = now.AddHours(-3 - index * 7);
            var status = index < 12 ? CredentialDocumentStatusConstants.Pending : index < 16 ? CredentialDocumentStatusConstants.Approved : index < 18 ? CredentialDocumentStatusConstants.Rejected : (CredentialDocumentStatusConstants?)null;
            if (status is null)
                break;

            var key = Guid.NewGuid();
            _context.AddItem(new StoredDocument(key) { Content = SamplePdf($"{cert} card") });
            var renewed = snapshot.ExpiresOn!.Value.AddYears(2);
            _context.AddItem(new CredentialDocument
            {
                ClinicianId = snapshot.ClinicianId, CredentialType = CredentialTypeConstants.Certification, Certification = snapshot.Certification, ExpiresOn = renewed,
                FileName = $"{cert.ToLowerInvariant()}-renewal.pdf", ContentType = "application/pdf", SizeBytes = SamplePdf($"{cert} card").Length, StorageKey = key,
                Status = status.Value, UploadedTimestamp = uploaded,
                ReviewedByUserId = status == CredentialDocumentStatusConstants.Pending ? null : admin,
                ReviewedTimestamp = status == CredentialDocumentStatusConstants.Pending ? null : uploaded.AddHours(5),
                RejectReason = status == CredentialDocumentStatusConstants.Rejected ? "The expiry date is cut off in the photo. Upload the whole card." : null,
                CredentialId = status == CredentialDocumentStatusConstants.Approved ? snapshot.Id : null,
            });
            if (status == CredentialDocumentStatusConstants.Approved)
            {
                snapshot.ExpiresOn = renewed;
                snapshot.LastReminderDays = null;
            }
        }

        // Some certificates with no upload yet run out in 7, 30 and 60 days (the radar's three buckets).
        int[] runsOutIn = [7, 7, 30, 30, 58, 58];
        foreach (var (snapshot, index) in expiring.Skip(18).Take(runsOutIn.Length).Select((s, i) => (s, i)))
            snapshot.ExpiresOn = todayDate.AddDays(runsOutIn[index]);

        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();
    }
}
