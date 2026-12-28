namespace Nullref.ShiftMarketplace.MockData;

public sealed partial class MockDataGenerator
{
    private static readonly string[] s_parking =
    [
        "Staff garage B, level 2. Validate your ticket at the front desk.",
        "Free lot behind the main building. Badge in at the east gate.",
        "Employee lot C, a five minute walk from the entrance.",
        "Street parking on Maple Avenue is free after 6 pm.",
    ];

    private static readonly string[] s_reportTo =
    [
        "Charge nurse", "Nursing supervisor", "Unit manager", "Staffing coordinator",
    ];

    /// <summary>
    /// Arrival details, orientation notes and a few booking threads, so the schedule, the board and the
    /// facility settings all have something to show. Orientation itself is derived: first-time pairs show it without any seeding.
    /// </summary>
    private async Task SeedShiftDay(DateTime now)
    {
        var facilities = await _context.Facility.OrderBy(x => x.Name).ToListAsync();
        foreach (var (facility, fi) in facilities.Select((f, i) => (f, i)))
        {
            facility.OrientationNote = "Check in at the front desk 20 minutes early for a badge, a locker and a quick tour. Your charge nurse will walk you through the unit.";
            var units = await _context.FacilityUnit.Where(x => x.FacilityId == facility.Id).OrderBy(x => x.Name).ToListAsync();
            foreach (var (unit, ui) in units.Select((u, i) => (u, i)))
            {
                unit.ArrivalInstructions = $"Enter through the main lobby, take the elevator to floor {2 + ui % 5} and press the buzzer at the {unit.Name} doors.";
                unit.ParkingNotes = s_parking[(fi + ui) % s_parking.Length];
                unit.ReportToName = s_reportTo[(fi + ui) % s_reportTo.Length];
                unit.ReportToPhone = $"(312) 555-{(1000 + fi * 37 + ui * 11) % 9000 + 1000:D4}";
            }
        }

        await _context.SaveChangesAsync();

        // The clinician with the most shifts still to come gets the threads, so the schedule shows them.
        var demoId = _persona != Guid.Empty ? _persona : (await _context.Booking.AsNoTracking().Where(b => b.Status == BookingStatusConstants.Confirmed && b.Shift.StartTimestamp > now)
            .GroupBy(b => b.ClinicianId).Select(g => new { Id = g.Key, N = g.Count() }).OrderByDescending(x => x.N).ThenBy(x => x.Id).FirstOrDefaultAsync())?.Id;
        if (demoId is null)
            return;
        var demo = await _context.Clinician.AsNoTracking().FirstAsync(x => x.Id == demoId);

        var bookings = await _context.Booking.AsNoTracking()
            .Where(b => b.ClinicianId == demo.Id && b.Status == BookingStatusConstants.Confirmed && b.Shift.StartTimestamp > now)
            .OrderBy(b => b.Shift.StartTimestamp).Select(b => new { b.Id, b.Shift.FacilityId }).Take(3).ToListAsync();
        var clinicianUser = await _context.AppUser.AsNoTracking().FirstAsync(x => x.Id == demo.AppUserId);

        foreach (var (booking, index) in bookings.Select((b, i) => (b, i)))
        {
            var manager = await _context.FacilityUser.AsNoTracking().Where(x => x.FacilityId == booking.FacilityId).Select(x => x.AppUser).FirstOrDefaultAsync();
            if (manager is null)
                continue;

            var script = new (AppUser Sender, string Body)[]
            {
                (clinicianUser, "Hi, this is my first time at your facility. Where should I park?"),
                (manager, "Welcome! Use the staff lot behind the main building and come in through the east entrance. Ask for the charge nurse at the desk."),
                (clinicianUser, "Thank you, I will be there 20 minutes early."),
            };
            var at = now.AddHours(-20 - index * 3);
            foreach (var (sender, body) in script)
            {
                at = at.AddMinutes(37);
                _context.AddItem(new ShiftMessage
                {
                    BookingId = booking.Id, FacilityId = booking.FacilityId, SenderUserId = sender.Id, SenderRole = sender.Role,
                    SenderName = sender.DisplayName, Body = body, SentTimestamp = at,
                });
            }
        }

        await _context.SaveChangesAsync();
    }
}
