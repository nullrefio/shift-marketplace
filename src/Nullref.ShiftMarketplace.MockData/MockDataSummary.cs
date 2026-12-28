namespace Nullref.ShiftMarketplace.MockData;

public sealed class MockDataSummary
{
    public int Facilities { get; set; }
    public int Units { get; set; }
    public int TimeZones { get; set; }
    public int Clinicians { get; set; }
    public int Shifts { get; set; }
    public int ShiftsWithIncentive { get; set; }
    public Dictionary<ShiftStatusConstants, int> ShiftsByStatus { get; set; } = [];
    public Dictionary<BookingStatusConstants, int> BookingsByStatus { get; set; } = [];
    public int ReliabilityEvents { get; set; }
    public int Ratings { get; set; }
    public int Notifications { get; set; }
    public string Password { get; set; } = string.Empty;
    public List<string> Accounts { get; set; } = [];
    public List<string> Anchors { get; set; } = [];

    public override string ToString()
    {
        var lines = new List<string>
        {
            $"Facilities {Facilities} in {TimeZones} time zones, {Units} units; clinicians {Clinicians}",
            $"Shifts {Shifts} ({ShiftsWithIncentive} with an incentive): " + string.Join(", ", ShiftsByStatus.OrderBy(x => x.Key).Select(x => $"{x.Key} {x.Value}")),
            "Bookings: " + string.Join(", ", BookingsByStatus.OrderBy(x => x.Key).Select(x => $"{x.Key} {x.Value}")),
            $"Reliability events {ReliabilityEvents}; ratings {Ratings}; notification log rows {Notifications}",
            $"Password for every account: {Password}",
        };
        lines.AddRange(Accounts.Select(x => "  " + x));
        lines.AddRange(Anchors.Select(x => "Demo anchor: " + x));
        return string.Join(Environment.NewLine, lines);
    }
}
