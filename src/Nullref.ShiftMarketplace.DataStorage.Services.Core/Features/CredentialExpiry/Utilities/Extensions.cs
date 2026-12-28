using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.CredentialExpiry.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.CredentialExpiry.Utilities;

public static class Extensions
{
    /// <summary>Confirmed shifts that start after the credential runs out.</summary>
    internal static int ShiftsAfter(this List<UpcomingBooking> upcoming, Guid clinicianId, DateOnly expires)
        => upcoming.Count(b => b.ClinicianId == clinicianId && DateOnly.FromDateTime(b.StartTimestamp) > expires);

    internal static CredentialExpiryRowModel ToListModel(this DbEntity.ClinicianCredentialSnapshot s, DateOnly today, List<UpcomingBooking> upcoming)
    {
        var expires = s.ExpiresOn!.Value;
        return new CredentialExpiryRowModel
        {
            CredentialSnapshotId = s.Id, ClinicianId = s.ClinicianId, ClinicianName = $"{s.Clinician.FirstName} {s.Clinician.LastName}",
            ClinicianDiscipline = s.Clinician.Discipline, CredentialType = s.CredentialType, Certification = s.Certification, State = s.State,
            ExpiresOn = LocalDate.FromDateOnly(expires), DaysLeft = expires.DayNumber - today.DayNumber, ShiftsAtRisk = ShiftsAfter(upcoming, s.ClinicianId, expires),
        };
    }
}
