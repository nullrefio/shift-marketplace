namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Utilities;

/// <summary>What a clinician needs to find the unit, in the words used in the confirmation and reminder.</summary>
public static class ArrivalDetails
{
    /// <summary>The sentences to add to a booking message, each starting with a space, or empty when the unit has nothing to say.</summary>
    public static string Describe(DbEntity.FacilityUnit unit, DbEntity.Facility facility, bool needsOrientation)
    {
        var text = new System.Text.StringBuilder();
        if (!string.IsNullOrWhiteSpace(unit.ArrivalInstructions))
            text.Append(" Arrival: ").Append(unit.ArrivalInstructions.Trim().TrimEnd('.')).Append('.');
        if (!string.IsNullOrWhiteSpace(unit.ParkingNotes))
            text.Append(" Parking: ").Append(unit.ParkingNotes.Trim().TrimEnd('.')).Append('.');
        var contact = ReportTo(unit);
        if (contact.Length > 0)
            text.Append(' ').Append(contact);
        if (needsOrientation && !string.IsNullOrWhiteSpace(facility.OrientationNote))
            text.Append(" First time here: ").Append(facility.OrientationNote.Trim().TrimEnd('.')).Append('.');
        return text.ToString();
    }

    /// <summary>"Ask for Dana Kim, (312) 555-0100." or empty. Used as the short <c>arrival</c> merge field in texts.</summary>
    public static string ReportTo(DbEntity.FacilityUnit? unit)
    {
        if (unit is null || (string.IsNullOrWhiteSpace(unit.ReportToName) && string.IsNullOrWhiteSpace(unit.ReportToPhone)))
            return string.Empty;
        var who = string.Join(", ", new[] { unit.ReportToName?.Trim(), unit.ReportToPhone?.Trim() }.Where(x => !string.IsNullOrEmpty(x)));
        return $"Ask for {who}.";
    }
}
