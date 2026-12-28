using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Compliance.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Compliance.Utilities;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Compliance.Services;

public interface IComplianceService
{
    [QueryMethod("List")]
    Task<List<ComplianceRowModel>> ListFacility(Guid facilityId, ComplianceExportFilterModel range);

    [QueryMethod("Export")]
    Task<CsvFileModel> ExportFacility(Guid facilityId, ComplianceExportFilterModel range);
}

/// <summary>
/// The compliance export: every worked shift of one facility in a date range, with the clinician, the credentials
/// that were valid <b>on the shift date</b> (read from the check stored on the booking, never from today's credentials), who approved, and
/// the check-in and check-out. Needs <c>ComplianceExport</c>; a facility user gets their own facility only (another is a 404).
/// </summary>
[ScopedLifetime]
public class ComplianceService : ServiceBase, IComplianceService
{
    private const string AcceptAction = "AcceptBookingCommand";

    public ComplianceService(IServiceConfiguration serviceConfiguration) : base(serviceConfiguration)
    {
    }

    public async Task<List<ComplianceRowModel>> ListFacility(Guid facilityId, ComplianceExportFilterModel range)
    {
        range.Validate();
        await RequirePermission(PermissionConstants.ComplianceExport);
        var facility = await GetVisibleFacility(facilityId);
        return await Rows(facility, range);
    }

    public async Task<CsvFileModel> ExportFacility(Guid facilityId, ComplianceExportFilterModel range)
    {
        range.Validate();
        await RequirePermission(PermissionConstants.ComplianceExport);
        var facility = await GetVisibleFacility(facilityId);
        var rows = await Rows(facility, range);

        var csv = new CsvWriter().Row("Shift date", "Unit", "Discipline", "Scheduled start", "Scheduled end", "Clinician", "Credentials valid on",
            "Credentials", "Booked", "Approved by", "Checked in", "Checked out");
        foreach (var r in rows)
            csv.Row(r.ShiftDate.ToString("yyyy-MM-dd", null), r.UnitName, r.Discipline.ToString(), Stamp(r.ScheduledStart), Stamp(r.ScheduledEnd), r.ClinicianName,
                r.CredentialsValidOn?.ToString("yyyy-MM-dd", null) ?? string.Empty,
                r.CredentialsRecorded ? string.Join("; ", r.Credentials) : "Not recorded when this shift was booked",
                Stamp(r.BookedAt), r.ApprovedBy, r.CheckedIn is { } i ? Stamp(i) : string.Empty, r.CheckedOut is { } o ? Stamp(o) : string.Empty);

        return new CsvFileModel
        {
            FileName = $"compliance-{Slug(facility.Name)}-{range.From:yyyyMMdd}-{range.To:yyyyMMdd}.csv",
            Content = csv.ToBytes(),
        };
    }

    private async Task<List<ComplianceRowModel>> Rows(DbEntity.Facility facility, ComplianceExportFilterModel range)
    {
        var zone = DateTimeZoneProviders.Tzdb[facility.TimeZoneId];
        var fromUtc = range.From.AtStartOfDayInZone(zone).ToInstant().ToDateTimeUtc();
        var toUtc = range.To.PlusDays(1).AtStartOfDayInZone(zone).ToInstant().ToDateTimeUtc();

        // Worked = the clinician checked in. A cancelled booking, or one never started, is not a worked shift.
        var bookings = await _context.Booking.AsNoTracking()
            .Where(x => x.Shift.FacilityId == facility.Id && x.CheckInTimestamp != null && x.Shift.StartTimestamp >= fromUtc && x.Shift.StartTimestamp < toUtc)
            .OrderBy(x => x.Shift.StartTimestamp).ThenBy(x => x.Id)
            .Select(x => new
            {
                BookingId = x.Id, x.ShiftId, x.ClinicianId, x.BookedTimestamp, x.CheckInTimestamp, x.CheckOutTimestamp, x.SourceRequestId, x.EligibilitySnapshotJson,
                x.Shift.StartTimestamp, x.Shift.EndTimestamp, x.Shift.Discipline, UnitName = x.Shift.FacilityUnit.Name,
                ClinicianFirst = x.Clinician.FirstName, ClinicianLast = x.Clinician.LastName,
            })
            .ToListAsync();

        var requestIds = bookings.Where(x => x.SourceRequestId != null).Select(x => (Guid?)x.SourceRequestId).ToList();
        var approvers = requestIds.Count == 0
            ? new Dictionary<Guid, DbEntity.AuditEvent>()
            : (await _context.AuditEvent.AsNoTracking()
                .Where(x => x.Action == AcceptAction && requestIds.Contains(x.EntityId))
                .ToListAsync())
                .GroupBy(x => x.EntityId!.Value)
                .ToDictionary(g => g.Key, g => g.First());

        var actorIds = approvers.Values.Select(x => x.ActorUserId).OfType<Guid>().Distinct().ToList();
        var names = await _context.AppUser.AsNoTracking().Where(x => actorIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.DisplayName);

        LocalDateTime Local(DateTime utc) => FacilityCalendar.ToLocal(FacilityCalendar.FromUtc(utc), zone);

        return bookings.Select(b =>
        {
            var snapshot = EligibilitySnapshot.FromJson(b.EligibilitySnapshotJson);
            var start = Local(b.StartTimestamp);
            return new ComplianceRowModel
            {
                ShiftId = b.ShiftId,
                BookingId = b.BookingId,
                ShiftDate = start.Date,
                UnitName = b.UnitName,
                Discipline = b.Discipline,
                ScheduledStart = start,
                ScheduledEnd = Local(b.EndTimestamp),
                ClinicianId = b.ClinicianId,
                ClinicianName = $"{b.ClinicianFirst} {b.ClinicianLast}".Trim(),
                CredentialsRecorded = snapshot is not null,
                CredentialsValidOn = snapshot is null ? null : new LocalDate(snapshot.ValidOn.Year, snapshot.ValidOn.Month, snapshot.ValidOn.Day),
                Credentials = snapshot?.Credentials.Select(Describe).ToList() ?? [],
                BookedAt = Local(b.BookedTimestamp),
                ApprovedBy = ApprovedBy(b.SourceRequestId, approvers, names),
                CheckedIn = b.CheckInTimestamp is { } cin ? Local(cin) : null,
                CheckedOut = b.CheckOutTimestamp is { } cout ? Local(cout) : null,
            };
        }).ToList();
    }

    private static string ApprovedBy(Guid? requestId, Dictionary<Guid, DbEntity.AuditEvent> approvers, Dictionary<Guid, string> names)
    {
        if (requestId is null) return "Claimed by the clinician; no approval step";
        if (!approvers.TryGetValue(requestId.Value, out var audit)) return "Accepted (approver not recorded)";
        var name = audit.ActorUserId is { } id && names.TryGetValue(id, out var n) ? n : "an account that no longer exists";
        return audit.ActorRole is { Length: > 0 } role ? $"{name} ({role})" : name;
    }

    /// <summary>"RN license, IL, valid to 2027-03-01".</summary>
    private static string Describe(SnapshotCredential c)
    {
        var what = c.Type switch
        {
            CredentialTypeConstants.Certification => c.Certification is { } cert ? AnalyticsMath.Label(cert) : "Certification",
            CredentialTypeConstants.StateLicense => $"{Discipline(c)} license",
            CredentialTypeConstants.MultistateLicense => $"{Discipline(c)} multistate license",
            CredentialTypeConstants.ExclusionCheck => "Exclusion check clear",
            _ => c.Type.ToString(),
        };
        var state = string.IsNullOrEmpty(c.State) ? string.Empty : $", {c.State}";
        var until = c.ExpiresOn is { } d ? $", valid to {d:yyyy-MM-dd}" : ", no expiry";
        return what + state + until;
    }

    private static string Discipline(SnapshotCredential c) => c.Discipline is { } d ? AnalyticsMath.Label(d) : "Professional";

    private static string Stamp(LocalDateTime value) => value.ToString("yyyy-MM-dd HH:mm", null);

    private static string Slug(string name) => new string(name.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray()).Trim('-');
}
