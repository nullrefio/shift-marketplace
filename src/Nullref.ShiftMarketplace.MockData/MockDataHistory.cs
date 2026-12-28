using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Reliability.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.ShiftOffer.Utilities;
using Nullref.ShiftMarketplace.Integrations.Notifications.Services;
using Nullref.ShiftMarketplace.Integrations.Notifications.Templates;

namespace Nullref.ShiftMarketplace.MockData;

/// <summary>
/// Months of older history. The recent weeks go through the real services day by day; that is too slow for half a year,
/// so everything older than the simulated window is written straight to the database in its final state: shifts at every ending, bookings with
/// check-in and check-out, cancellations, no-shows, ratings, reliability events and notification log rows. Posted and booked times are spread so
/// time-to-fill has a real distribution; nights, weekends and winter fill less often. Seeded by the generator's random source, dates relative to today.
/// </summary>
public sealed partial class MockDataGenerator
{
    private const int HistoryBatchDays = 7;

    private readonly HashSet<Guid> _historyClinicians = [];
    private readonly Dictionary<Guid, List<(DateTime Start, DateTime End)>> _busy = [];
    private readonly HashSet<(Guid ClinicianId, Guid ShiftId, DateOnly Day)> _viewed = [];

    /// <summary>First day of history: the first of the month six months back, so every month in the window is a whole month.</summary>
    public static DateTime HistoryStart(DateTime today)
    {
        var back = today.AddMonths(-6);
        return new DateTime(back.Year, back.Month, 1, 0, 0, 0, DateTimeKind.Utc);
    }

    private async Task GenerateHistory(DateTime from, DateTime lastDay, List<Guid> facilityIds)
    {
        var facilities = await _context.Facility.AsNoTracking().Where(x => facilityIds.Contains(x.Id)).ToListAsync();
        var units = await _context.FacilityUnit.AsNoTracking().ToListAsync();
        var cards = await _context.RateCard.AsNoTracking().ToListAsync();
        var clinicians = await _context.Clinician.AsNoTracking().Select(x => new { x.Id, x.Discipline, x.TimeZoneId }).ToListAsync();
        var pools = clinicians.GroupBy(x => (x.Discipline, x.TimeZoneId)).ToDictionary(g => g.Key, g => g.Select(x => x.Id).ToArray());
        var dayIndex = 0;
        _historyEnd = lastDay;

        for (var day = from; day <= lastDay; day = day.AddDays(1), dayIndex++)
        {
            foreach (var facility in facilities)
            {
                var zone = NodaTime.DateTimeZoneProviders.Tzdb[facility.TimeZoneId];
                var date = new NodaTime.LocalDate(day.Year, day.Month, day.Day);
                var weekend = date.DayOfWeek is NodaTime.IsoDayOfWeek.Saturday or NodaTime.IsoDayOfWeek.Sunday;
                var winter = day.Month is 12 or 1 or 2;
                var facilityUnits = units.Where(x => x.FacilityId == facility.Id).ToList();
                var count = _rng.Next(2, 6) + (winter && _rng.NextDouble() < 0.35 ? 1 : 0);

                for (var n = 0; n < count; n++)
                {
                    var unit = facilityUnits[_rng.Next(facilityUnits.Count)];
                    var options = DisciplinesFor(unit.UnitType);
                    var discipline = options[_rng.Next(options.Length)];
                    var kind = _rng.Next(3);
                    var (startHour, hours) = kind == 0 ? (7, 12) : kind == 1 ? (15, 8) : (19, 12);
                    var night = kind == 2;
                    var localStart = date.At(new NodaTime.LocalTime(startHour, 0));
                    var start = DateTime.SpecifyKind(localStart.InZoneLeniently(zone).ToDateTimeUtc(), DateTimeKind.Utc);
                    var end = start.AddHours(hours);
                    var type = Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Services.ShiftService.ShiftTypeOf(localStart.TimeOfDay);

                    // How far ahead it was posted: a quarter are short notice (under a day), the rest from a day to two weeks out.
                    var leadRoll = _rng.NextDouble();
                    var lead = TimeSpan.FromHours(leadRoll < 0.22 ? 3 + _rng.NextDouble() * 20
                        : leadRoll < 0.47 ? 26 + _rng.NextDouble() * 44
                        : leadRoll < 0.78 ? 75 + _rng.NextDouble() * 90
                        : 170 + _rng.NextDouble() * 160);
                    var hard = _rng.NextDouble() < (night || weekend ? 0.2 : 0.1) + (winter ? 0.04 : 0) + (lead.TotalHours < 24 ? 0.25 : 0);
                    var card = cards.Where(x => x.FacilityId == facility.Id && x.Discipline == discipline && x.ShiftType == type).OrderByDescending(x => x.EffectiveFrom).FirstOrDefault();
                    if (card is null)
                        continue;

                    var shift = new Shift
                    {
                        FacilityId = facility.Id, FacilityUnitId = unit.Id, Discipline = discipline, StartTimestamp = start, EndTimestamp = end, TimeZoneId = facility.TimeZoneId,
                        ShiftType = type, UnpaidBreakMinutes = hours >= 12 ? 30 : 0,
                        RequiredCertifications = [.. UnitCertificationDefaults.For(unit.UnitType, discipline)],
                        BillRate = card.BillRate, PayRate = card.PayRate, IncentiveAmount = hard ? _rng.Next(10, 26) : 0, IncentiveNote = hard ? "Hard to fill: short notice" : null,
                        ClaimMode = facility.ClaimMode, Status = ShiftStatusConstants.Unfilled,
                    };
                    var posted = start - lead;
                    shift.PostedTimestamp = posted;
                    _context.AddItem(shift);

                    // Quotas: every ten days each facility has a shift its facility cancelled and one nobody took, so every month shows all three endings.
                    var forceCancel = n == 0 && dayIndex % 10 == 3;
                    var forceUnfilled = n == 0 && dayIndex % 10 == 7;

                    // Supply when it was posted: how many clinicians nearby could take it. Thin supply (nights, weekends, winter, ICU and ER, scarce
                    // disciplines) is what makes a shift hard to fill, so the fill rate and the time to fill both follow from it.
                    var poolSize = pools.TryGetValue((discipline, facility.TimeZoneId), out var poolIds) ? poolIds.Length : 0;
                    var eligible = (int)Math.Round(poolSize * (0.1 + _rng.NextDouble() * 0.5) * (night ? 0.7 : 1) * (weekend ? 0.8 : 1) * (winter ? 0.85 : 1)
                        * (unit.UnitType is UnitTypeConstants.Icu or UnitTypeConstants.Er ? 0.6 : 1));
                    if (eligible == 0 && poolSize > 0 && _rng.NextDouble() < 0.7)
                        eligible = 1;
                    shift.EligibleCountAtPost = eligible;
                    var pFill = eligible == 0 ? 0.12
                        : Math.Min(0.985, 0.62 + 0.36 * (1 - Math.Exp(-eligible / 2.5d)) - (lead.TotalHours < 24 ? 0.12 : 0) + (hard ? 0.12 : 0));

                    AddOffered(shift, discipline, facility, posted, zone);
                    if (forceCancel || (!forceUnfilled && _rng.NextDouble() < 0.04))
                    {
                        await CancelByFacility(shift, facility, posted, pools);
                        continue;
                    }

                    if (forceUnfilled || _rng.NextDouble() >= pFill)
                    {
                        // Nobody took it. Sometimes the facility gives up on it before the start (a cancellation because it was not filled), which
                        // counts as missed revenue the same way.
                        if (!forceUnfilled && _rng.NextDouble() < 0.3)
                        {
                            shift.Status = ShiftStatusConstants.Cancelled;
                            shift.CancelledTimestamp = start.AddHours(-(1 + _rng.NextDouble() * 5));
                            shift.CancellationReason = CancellationReasonConstants.Unfilled;
                        }

                        continue;
                    }

                    // Time to fill: mostly within a day, a long tail; slower at night, on weekends and in winter, faster with an incentive.
                    var mean = 14d * (1 + 3 / (1 + eligible / 2d)) * (night ? 1.3 : 1) * (weekend ? 1.4 : 1) * (winter ? 1.25 : 1) * (hard ? 0.6 : 1) * (facility.ClaimMode == ClaimModeConstants.Request ? 1.3 : 1);
                    var fill = TimeSpan.FromHours(Math.Min(-Math.Log(1 - _rng.NextDouble()) * mean + 0.2, Math.Max(0.2, (lead.TotalHours - 2) * 0.95)));
                    var booked = posted + fill;
                    if (facility.ClaimMode == ClaimModeConstants.Request)
                        booked += TimeSpan.FromMinutes(20 + _rng.Next(0, 300));
                    if (booked >= start.AddHours(-1))
                        booked = start.AddHours(-1 - _rng.NextDouble() * 4);
                    PlayOut(shift, facility, booked, pools, zone);
                }
            }

            if (dayIndex % HistoryBatchDays == HistoryBatchDays - 1 || day == lastDay)
            {
                await _context.SaveChangesAsync();
                _context.ChangeTracker.Clear();
            }
        }
    }

    private Guid? PickClinician(Shift shift, Dictionary<(DisciplineConstants, string), Guid[]> pools, Guid? not = null)
    {
        if (!pools.TryGetValue((shift.Discipline, TimeZoneOf(shift)), out var pool))
            return null;
        for (var attempt = 0; attempt < 30; attempt++)
        {
            // Most shifts go to a core group who work a lot; the rest of the pool picks up the odd one.
            var id = _rng.NextDouble() < 0.7 ? pool[_rng.Next(Math.Max(1, pool.Length * 2 / 5))] : pool[_rng.Next(pool.Length)];
            if (id == not)
                continue;
            if (!ActiveOn(id, shift.StartTimestamp))
                continue;
            if (_busy.TryGetValue(id, out var list) && list.Any(x => x.Start < shift.EndTimestamp.AddHours(10) && x.End.AddHours(10) > shift.StartTimestamp))
                continue;
            return id;
        }

        return null;
    }

    private DateTime _historyEnd;
    private readonly Dictionary<Guid, (DateTime From, DateTime To)> _activeWindow = [];

    /// <summary>
    /// About one clinician in ten joined recently (no shifts before three weeks ago) and one in ten drifted away (nothing in the last six weeks),
    /// so the pool report has new and lapsed clinicians to show.
    /// </summary>
    private bool ActiveOn(Guid clinicianId, DateTime start)
    {
        if (!_activeWindow.TryGetValue(clinicianId, out var window))
        {
            var roll = _rng.NextDouble();
            window = roll < 0.10 ? (_historyEnd.AddDays(-20), DateTime.MaxValue)
                : roll < 0.20 ? (DateTime.MinValue, _historyEnd.AddDays(-42))
                : (DateTime.MinValue, DateTime.MaxValue);
            _activeWindow[clinicianId] = window;
        }

        return start >= window.From && start < window.To;
    }

    private static string TimeZoneOf(Shift shift) => shift.TimeZoneId;

    private void Reserve(Guid clinicianId, Shift shift)
    {
        if (!_busy.TryGetValue(clinicianId, out var list))
            _busy[clinicianId] = list = [];
        list.Add((shift.StartTimestamp, shift.EndTimestamp));
        _historyClinicians.Add(clinicianId);
    }

    private Dictionary<Guid, Clinician>? _clinicianIndex;
    private Dictionary<Guid, Facility>? _facilityIndex;
    private Dictionary<Guid, FacilityUnit>? _unitIndex;
    private readonly Dictionary<Guid, string> _shortCodes = [];

    /// <summary>
    /// One notification in the past: its log row and, when it was delivered, the full message in the outbox rendered from the same built-in
    /// templates a live send uses, so "View message" and the clinician's Messages page have something real to show.
    /// </summary>
    private void Notify(Guid? clinicianId, Shift shift, NotificationKindConstants kind, NotificationChannelConstants channel, DateTime sent)
    {
        var roll = _rng.NextDouble();
        var status = roll < 0.96 ? NotificationStatusConstants.Delivered : roll < 0.99 ? NotificationStatusConstants.Skipped : NotificationStatusConstants.Failed;
        var log = new NotificationLog
        {
            ClinicianId = clinicianId, RecipientUserId = clinicianId is { } c ? _userByClinician[c] : null, ShiftId = shift.Id, Kind = kind, Channel = channel,
            Status = status,
            Reason = status == NotificationStatusConstants.Skipped ? "Daily throttle held" : status == NotificationStatusConstants.Failed ? "Provider unavailable" : null,
            SentTimestamp = DateTime.SpecifyKind(sent, DateTimeKind.Utc),
        };
        _context.AddItem(log);
        if (status is not (NotificationStatusConstants.Delivered or NotificationStatusConstants.Failed) || clinicianId is not { } id)
            return;

        _clinicianIndex ??= _context.Clinician.Local.ToDictionary(x => x.Id);
        _facilityIndex ??= _context.Facility.Local.ToDictionary(x => x.Id);
        _unitIndex ??= _context.FacilityUnit.Local.ToDictionary(x => x.Id);
        var clinician = _clinicianIndex[id];
        var facility = _facilityIndex[shift.FacilityId];
        var unit = _unitIndex[shift.FacilityUnitId];

        if (!_shortCodes.TryGetValue(shift.Id, out var code))
        {
            code = Guid.NewGuid().ToString("N")[..8];
            _shortCodes[shift.Id] = code;
            _context.AddItem(new ShortLink { Code = code, ShiftId = shift.Id });
        }

        var fields = new Dictionary<string, string>(NotificationTemplates.Fields(shift, facility.Name, unit.Name))
        {
            ["name"] = $"{clinician.FirstName} {clinician.LastName}",
            ["firstName"] = clinician.FirstName,
            ["link"] = $"https://shiftmarketplace.cc/s/{code}",
        };
        fields["linkLine"] = $"Open in Shift Marketplace: {fields["link"]}";
        var (subject, body) = Wording(kind, fields);
        fields["subject"] = subject;
        fields["body"] = body;

        var template = BuiltInTemplates.Get(kind, channel);
        var composed = MessageComposer.Fill(template, template, fields, channel, $"{kind}.{channel}");
        var at = DateTime.SpecifyKind(sent, DateTimeKind.Utc);
        var row = new NotificationOutbox
        {
            ClinicianId = id, RecipientUserId = _userByClinician[id], ShiftId = shift.Id, Kind = kind, Channel = channel,
            ToAddress = channel switch { NotificationChannelConstants.Sms => clinician.Phone ?? "unknown", NotificationChannelConstants.Push => "device:" + code, _ => clinician.Email ?? "unknown" },
            Subject = composed.Subject, BodyText = composed.Text, BodyHtml = composed.Html, TemplateKey = composed.TemplateKey,
            Status = status, QueuedTimestamp = at,
        };
        if (status == NotificationStatusConstants.Delivered)
        {
            row.ProviderMessageId = $"{(channel == NotificationChannelConstants.Sms ? "sm" : channel == NotificationChannelConstants.Push ? "pu" : "em")}_{Guid.NewGuid():N}"[..23];
            row.SentTimestamp = at.AddSeconds(30);
            row.DeliveredTimestamp = at.AddSeconds(38);
        }
        else
        {
            row.FailureReason = log.Reason;
        }

        _context.AddItem(row);
        log.OutboxMessageId = row.Id;
    }

    /// <summary>The headline and the detail the services write for each kind (the same words as <c>BookingService</c> and the jobs).</summary>
    private static (string Subject, string Body) Wording(NotificationKindConstants kind, Dictionary<string, string> f)
    {
        var place = $"{f["facility"]}, {f["unit"]}: {f["when"]}.";
        return kind switch
        {
            NotificationKindConstants.ShiftOffered => ($"New {f["discipline"]} shift at {f["facility"]}", place),
            NotificationKindConstants.ClaimConfirmed or NotificationKindConstants.RequestAccepted => ("You're booked", place),
            NotificationKindConstants.RequestDeclined => ("The shift was filled", $"The {f["discipline"]} shift at {f["facility"]} on {f["when"]} went to someone else."),
            NotificationKindConstants.ShiftCancelled => ("Your shift was cancelled", $"{f["facility"]} cancelled the {f["discipline"]} shift on {f["when"]}."),
            NotificationKindConstants.ShiftReminder => ("Your shift is coming up", place),
            _ => ("Shift update", place),
        };
    }

    private void AddOffered(Shift shift, DisciplineConstants discipline, Facility facility, DateTime posted, NodaTime.DateTimeZone zone)
    {
        _ = facility;
        _ = zone;
        if (!_cliniciansByDiscipline.TryGetValue(discipline, out var pool) || pool.Count == 0)
            return;
        for (var i = 0; i < 3; i++)
        {
            var clinicianId = pool[_rng.Next(pool.Count)];
            Notify(clinicianId, shift, NotificationKindConstants.ShiftOffered, i == 0 ? NotificationChannelConstants.Push : i == 1 ? NotificationChannelConstants.Sms : NotificationChannelConstants.Email, posted.AddMinutes(2 + i));
            if (_rng.NextDouble() < 0.5)
                View(clinicianId, shift, posted.AddMinutes(10 + _rng.Next(0, 24 * 60)));
        }
    }

    private async Task CancelByFacility(Shift shift, Facility facility, DateTime posted, Dictionary<(DisciplineConstants, string), Guid[]> pools)
    {
        await Task.CompletedTask;
        var cancelledAt = posted + TimeSpan.FromHours(6 + _rng.NextDouble() * Math.Max(1, (shift.StartTimestamp - posted).TotalHours - 8));
        shift.Status = ShiftStatusConstants.Cancelled;
        shift.CancelledTimestamp = cancelledAt;
        shift.CancellationReason = _rng.NextDouble() < 0.5 ? CancellationReasonConstants.FacilityCensusLow : CancellationReasonConstants.FacilityNoLongerNeeded;

        // Half of them had been booked: that booking is cancelled by the facility, with a fee when it was inside the window.
        if (_rng.NextDouble() >= 0.5 || PickClinician(shift, pools) is not { } clinicianId)
            return;
        var booked = posted + TimeSpan.FromHours(Math.Min(4, (cancelledAt - posted).TotalHours / 2));
        shift.FilledTimestamp = DateTime.SpecifyKind(booked, DateTimeKind.Utc);
        var late = (shift.StartTimestamp - cancelledAt).TotalHours <= facility.FacilityCancelWindowHours;
        _context.AddItem(new Booking
        {
            ShiftId = shift.Id, ClinicianId = clinicianId, Status = BookingStatusConstants.CancelledByFacility, BookedTimestamp = booked, CancelledTimestamp = cancelledAt,
            CancellationReason = shift.CancellationReason, CancellationFeeAmount = late ? facility.FacilityCancelFeeAmount : 0m,
        });
        Notify(clinicianId, shift, NotificationKindConstants.ShiftCancelled, NotificationChannelConstants.Push, cancelledAt);
    }

    /// <summary>The booked shift's ending: completed (some late), a clinician cancellation (rebooked or not), or a no-show.</summary>
    private void PlayOut(Shift shift, Facility facility, DateTime booked, Dictionary<(DisciplineConstants, string), Guid[]> pools, NodaTime.DateTimeZone zone)
    {
        _ = zone;
        if (PickClinician(shift, pools) is not { } clinicianId)
            return;
        Reserve(clinicianId, shift);
        shift.FilledTimestamp = DateTime.SpecifyKind(booked, DateTimeKind.Utc); // the first booking, even if that clinician later cancels
        Reach(clinicianId, shift, booked);
        var roll = _rng.NextDouble();
        var confirmKind = facility.ClaimMode == ClaimModeConstants.InstantBook ? NotificationKindConstants.ClaimConfirmed : NotificationKindConstants.RequestAccepted;

        if (roll < 0.04)
        {
            // The clinician cancels, sometimes inside the window (a reliability event).
            var cancelledAt = shift.StartTimestamp.AddHours(-(2 + _rng.NextDouble() * 120));
            if (cancelledAt <= booked)
                cancelledAt = booked.AddHours(1);
            var late = (shift.StartTimestamp - cancelledAt).TotalHours <= facility.ClinicianCancelWindowHours;
            var cancelled = AddBooking(shift, clinicianId, BookingStatusConstants.CancelledByClinician, booked);
            cancelled.CancelledTimestamp = cancelledAt;
            cancelled.CancellationReason = _rng.NextDouble() < 0.4 ? CancellationReasonConstants.ClinicianIllness : CancellationReasonConstants.ClinicianUnavailable;
            Notify(clinicianId, shift, confirmKind, NotificationChannelConstants.Email, booked);
            if (late)
                AddEvent(clinicianId, cancelled, ReliabilityEventConstants.LateCancel, cancelledAt);

            // Often another clinician picks it up before the start.
            var rebookAt = cancelledAt.AddHours(1 + _rng.NextDouble() * 10);
            if (_rng.NextDouble() < 0.6 && rebookAt < shift.StartTimestamp.AddHours(-1) && PickClinician(shift, pools, clinicianId) is { } next)
            {
                Reserve(next, shift);
                Reach(next, shift, rebookAt);
                Complete(shift, facility, next, rebookAt, confirmKind, forceOnTime: true);
            }
            else
                shift.Status = ShiftStatusConstants.Unfilled;
            return;
        }

        if (roll < 0.07)
        {
            var noShow = AddBooking(shift, clinicianId, BookingStatusConstants.NoShow, booked);
            Notify(clinicianId, shift, confirmKind, NotificationChannelConstants.Email, booked);
            Notify(clinicianId, shift, NotificationKindConstants.ShiftReminder, NotificationChannelConstants.Push, shift.StartTimestamp.AddHours(-3));
            AddEvent(clinicianId, noShow, ReliabilityEventConstants.NoShow, shift.StartTimestamp.AddMinutes(60));
            shift.Status = ShiftStatusConstants.Unfilled;
            return;
        }

        Complete(shift, facility, clinicianId, booked, confirmKind, forceOnTime: false);
    }

    private void Complete(Shift shift, Facility facility, Guid clinicianId, DateTime booked, NotificationKindConstants confirmKind, bool forceOnTime)
    {
        var late = !forceOnTime && _rng.NextDouble() < 0.07;
        var booking = AddBooking(shift, clinicianId, BookingStatusConstants.Completed, booked);
        booking.CheckInTimestamp = shift.StartTimestamp.AddMinutes(late ? facility.LateCheckInGraceMinutes + 5 + _rng.Next(0, 25) : -_rng.Next(2, 16));
        booking.CheckOutTimestamp = shift.EndTimestamp.AddMinutes(_rng.Next(-5, 25));
        booking.ReminderSentTimestamp = shift.StartTimestamp.AddHours(-3);
        shift.Status = ShiftStatusConstants.Completed;
        Notify(clinicianId, shift, confirmKind, NotificationChannelConstants.Email, booked);
        Notify(clinicianId, shift, NotificationKindConstants.ShiftReminder, NotificationChannelConstants.Push, shift.StartTimestamp.AddHours(-3));
        if (late)
            AddEvent(clinicianId, booking, ReliabilityEventConstants.LateCheckIn, booking.CheckInTimestamp.Value);

        if (_rng.NextDouble() < 0.7)
            _context.AddItem(new ShiftRating { BookingId = booking.Id, RatedParty = RatedPartyConstants.Clinician, Stars = _rng.NextDouble() < 0.8 ? _rng.Next(4, 6) : _rng.Next(2, 4) });
        if (_rng.NextDouble() < 0.6)
            _context.AddItem(new ShiftRating { BookingId = booking.Id, RatedParty = RatedPartyConstants.Facility, Stars = _rng.Next(3, 6) });
    }

    /// <summary>The clinician who booked had been offered the shift and had opened it first (the offer funnel counts that).</summary>
    private void Reach(Guid clinicianId, Shift shift, DateTime booked)
    {
        var seen = booked.AddMinutes(-(3 + _rng.Next(0, 55)));
        Notify(clinicianId, shift, NotificationKindConstants.ShiftOffered, NotificationChannelConstants.Push, seen.AddMinutes(-2));
        View(clinicianId, shift, seen);

        // At a request-mode facility the clinician asked rather than claimed, and a few others asked too and were not chosen.
        if (shift.ClaimMode != ClaimModeConstants.Request)
            return;
        if (!_requested.Add((shift.Id, clinicianId)))
            return;   // this clinician already asked for this shift (rebooked after a cancellation): one request per clinician and shift
        _context.AddItem(new ShiftRequest
        {
            ShiftId = shift.Id, ClinicianId = clinicianId, Status = ShiftRequestStatusConstants.Accepted, Note = "Available and happy to help.",
            RequestedTimestamp = DateTime.SpecifyKind(seen.AddMinutes(2), DateTimeKind.Utc), DecidedTimestamp = DateTime.SpecifyKind(booked, DateTimeKind.Utc),
        });
        if (!_cliniciansByDiscipline.TryGetValue(shift.Discipline, out var pool) || pool.Count == 0)
            return;
        for (var n = _rng.Next(0, 3); n > 0; n--)
        {
            var other = pool[_rng.Next(pool.Count)];
            if (other == clinicianId || !_requested.Add((shift.Id, other)))
                continue;
            Notify(other, shift, NotificationKindConstants.ShiftOffered, NotificationChannelConstants.Email, seen.AddMinutes(-30));
            View(other, shift, seen.AddMinutes(-20));
            _context.AddItem(new ShiftRequest
            {
                ShiftId = shift.Id, ClinicianId = other, Status = ShiftRequestStatusConstants.Declined,
                RequestedTimestamp = DateTime.SpecifyKind(seen.AddMinutes(-10), DateTimeKind.Utc), DecidedTimestamp = DateTime.SpecifyKind(booked, DateTimeKind.Utc),
            });
        }
    }

    private readonly HashSet<(Guid ShiftId, Guid ClinicianId)> _requested = [];

    private void View(Guid clinicianId, Shift shift, DateTime at)
    {
        var viewed = DateTime.SpecifyKind(at, DateTimeKind.Utc);
        if (viewed >= shift.StartTimestamp || !_viewed.Add((clinicianId, shift.Id, DateOnly.FromDateTime(viewed))))
            return;
        _context.AddItem(new ShiftView { ClinicianId = clinicianId, ShiftId = shift.Id, ViewedOn = DateOnly.FromDateTime(viewed), ViewedTimestamp = viewed });
    }

    private Booking AddBooking(Shift shift, Guid clinicianId, BookingStatusConstants status, DateTime booked)
    {
        var booking = new Booking { ShiftId = shift.Id, ClinicianId = clinicianId, Status = status, BookedTimestamp = DateTime.SpecifyKind(booked, DateTimeKind.Utc) };
        _context.AddItem(booking);
        return booking;
    }

    private void AddEvent(Guid clinicianId, Booking booking, ReliabilityEventConstants kind, DateTime at)
        => _context.AddItem(new ReliabilityEvent { ClinicianId = clinicianId, BookingId = booking.Id, Kind = kind, OccurredTimestamp = DateTime.SpecifyKind(at, DateTimeKind.Utc) });

    /// <summary>Scores for the clinicians who got history: the real rule, applied once to what was written directly.</summary>
    private async Task RecalculateHistoryReliability()
    {
        foreach (var clinicianId in _historyClinicians)
            await Get<IReliabilityService>().Recalculate(clinicianId);
        _context.ChangeTracker.Clear();
    }
}
