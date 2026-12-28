namespace Nullref.ShiftMarketplace.MockData;

/// <summary>The fixed ingredients of the mock agency. Everything random about it is chosen by the generator's seeded RNG.</summary>
public static class MockDataCatalog
{
    public sealed record FacilitySeed(string Name, string City, string State, string TimeZoneId, double Latitude, double Longitude, ClaimModeConstants ClaimMode, (string Name, UnitTypeConstants Type)[] Units);

    /// <summary>Eight facilities in four time zones (America/New_York, Chicago, Denver, Phoenix, Los_Angeles), thirty units.</summary>
    public static readonly FacilitySeed[] Facilities =
    [
        new("St. Mary Medical Center", "Dallas", "TX", "America/Chicago", 32.78, -96.80, ClaimModeConstants.Request,
            [("ICU", UnitTypeConstants.Icu), ("ER", UnitTypeConstants.Er), ("4 West Med-Surg", UnitTypeConstants.MedSurg), ("Rehab", UnitTypeConstants.Rehab)]),
        new("Lakeside General", "Chicago", "IL", "America/Chicago", 41.88, -87.63, ClaimModeConstants.InstantBook,
            [("MICU", UnitTypeConstants.Icu), ("Emergency", UnitTypeConstants.Er), ("NICU", UnitTypeConstants.Nicu), ("Telemetry", UnitTypeConstants.Telemetry)]),
        new("Mesa Valley Hospital", "Phoenix", "AZ", "America/Phoenix", 33.45, -112.07, ClaimModeConstants.Request,
            [("CCU", UnitTypeConstants.Icu), ("ER", UnitTypeConstants.Er), ("Med-Surg 2", UnitTypeConstants.MedSurg)]),
        new("Pacific Coast Regional", "Los Angeles", "CA", "America/Los_Angeles", 34.05, -118.24, ClaimModeConstants.InstantBook,
            [("ICU", UnitTypeConstants.Icu), ("Pediatrics", UnitTypeConstants.Pediatrics), ("OR / PACU", UnitTypeConstants.OrPacu), ("Telemetry", UnitTypeConstants.Telemetry)]),
        new("Cedar Ridge Health", "Denver", "CO", "America/Denver", 39.74, -104.99, ClaimModeConstants.Request,
            [("ICU", UnitTypeConstants.Icu), ("Med-Surg", UnitTypeConstants.MedSurg), ("Labor and Delivery", UnitTypeConstants.LaborAndDelivery), ("Rehab", UnitTypeConstants.Rehab)]),
        new("Harbor View Medical", "Seattle", "WA", "America/Los_Angeles", 47.61, -122.33, ClaimModeConstants.Request,
            [("ICU", UnitTypeConstants.Icu), ("ER", UnitTypeConstants.Er), ("Pediatrics", UnitTypeConstants.Pediatrics)]),
        new("Peachtree Community", "Atlanta", "GA", "America/New_York", 33.75, -84.39, ClaimModeConstants.InstantBook,
            [("ICU", UnitTypeConstants.Icu), ("Telemetry", UnitTypeConstants.Telemetry), ("Med-Surg", UnitTypeConstants.MedSurg), ("ER", UnitTypeConstants.Er)]),
        new("Gulf Breeze Hospital", "Miami", "FL", "America/New_York", 25.76, -80.19, ClaimModeConstants.Request,
            [("ICU", UnitTypeConstants.Icu), ("ER", UnitTypeConstants.Er), ("Med-Surg", UnitTypeConstants.MedSurg), ("NICU", UnitTypeConstants.Nicu)]),
    ];

    public static readonly string[] FirstNames =
        ["Avery", "Blake", "Casey", "Dana", "Eli", "Fran", "Gray", "Harper", "Indy", "Jules", "Kai", "Lane", "Morgan", "Nico", "Oakley", "Parker", "Quinn", "Reese", "Sam", "Tatum", "Uma", "Val", "Wren", "Xan", "Yael", "Zion"];

    public static readonly string[] LastNames =
        ["Alvarez", "Bennett", "Chen", "Dawson", "Ellis", "Foster", "Garcia", "Hughes", "Ibarra", "Jensen", "Kim", "Lopez", "Morris", "Nguyen", "Okafor", "Patel", "Quist", "Reyes", "Singh", "Tran", "Underwood", "Vega", "Walsh", "Xu", "Young", "Zimmer"];

    /// <summary>Multistate-license home states used for some clinicians (mock data; see StaticCompactRegistry).</summary>
    public static readonly string[] CompactStates = ["TX", "AZ", "CO", "GA", "FL"];

    /// <summary>A phone number in the reserved 555-01xx fictional range, in international form (what a text is addressed to).</summary>
    public static string Phone(int n) => $"+1212555{1000 + n % 9000:0000}";
}
