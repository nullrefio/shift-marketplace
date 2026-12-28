using Nullref.Common.ModelBases.Exceptions;
using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Recommendation.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Recommendation.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Recommendation.Utilities;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Tests;

/// <summary>The incentive recommended while posting, on hand-built history and through the service.</summary>
public class RecommendationTests
{
    private static readonly Guid Here = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private static readonly Guid Elsewhere = Guid.Parse("00000000-0000-0000-0000-000000000002");
    private static readonly DateTime Start = new(2026, 10, 5, 12, 0, 0, DateTimeKind.Utc);

    private static ShiftFact Fact(bool filled, decimal incentive = 0m, Guid? facility = null, DisciplineConstants discipline = DisciplineConstants.RegisteredNurse,
        ShiftTypeConstants type = ShiftTypeConstants.Day, double leadHours = 100, bool pool = false)
        => new()
        {
            ShiftId = Guid.NewGuid(), FacilityId = facility ?? Here, FacilityName = facility == Elsewhere ? "Other" : "Cedar Ridge Health", Discipline = discipline, ShiftType = type,
            StartUtc = Start, EndUtc = Start.AddHours(12), IncentiveAmount = incentive, Status = filled ? ShiftStatusConstants.Completed : ShiftStatusConstants.Unfilled,
            PostedUtc = Start.AddHours(-leadHours), WorkerSource = pool ? WorkerSourceConstants.FacilityFloatPool : WorkerSourceConstants.Agency,
        };

    private static List<ShiftFact> Many(int filled, int unfilled, decimal incentive = 0m, Guid? facility = null)
        => Enumerable.Range(0, filled).Select(_ => Fact(true, incentive, facility)).Concat(Enumerable.Range(0, unfilled).Select(_ => Fact(false, incentive, facility))).ToList();

    private static Features.Recommendation.Models.RecommendationModel Ask(List<ShiftFact> history, Guid? facility = null)
        => IncentiveRecommender.Recommend(history, facility ?? Here, "Cedar Ridge Health", DisciplineConstants.RegisteredNurse, ShiftTypeConstants.Day, LeadTimeBucketConstants.ThreeToSevenDays);

    [Fact]
    public void WhenShiftsFillWithoutAnIncentive_NoneIsRecommended()
    {
        var r = Ask(Many(18, 2));

        Assert.Equal(0m, r.IncentiveAmount);
        Assert.Equal(RecommendationBasisConstants.Facility, r.Basis);
        Assert.True(r.MeetsTarget);
        Assert.Equal(90m, r.FillRateWithoutPercent);
        Assert.Contains("No incentive needed: 90% of 20", r.Summary);
        Assert.Contains("Based on 20 similar shifts at Cedar Ridge Health", r.Summary);
    }

    [Fact]
    public void TheLowestIncentiveThatReachesTheTarget_IsRecommended()
    {
        var history = Many(6, 6).Concat(Many(5, 5, 15m)).Concat(Many(9, 1, 25m)).Concat(Many(10, 0, 40m)).ToList();

        var r = Ask(history);

        Assert.Equal(25m, r.IncentiveAmount);
        Assert.True(r.MeetsTarget);
        Assert.Equal(90m, r.FillRateWithPercent);
        Assert.Equal(50m, r.FillRateWithoutPercent);
        Assert.Equal(10, r.WithSampleSize);
        Assert.Equal(12, r.WithoutSampleSize);
        Assert.Contains("Add $25: 90% of 10 similar shifts", r.Summary);
        Assert.Contains("against 50% of 12 without", r.Summary);
    }

    [Fact]
    public void AmountsNearEachOther_CountAsOneBand()
    {
        var history = Many(4, 8).Concat(Many(3, 0, 24m)).Concat(Many(3, 0, 26m)).ToList();

        var r = Ask(history);

        Assert.Equal(25m, r.IncentiveAmount);
        Assert.Equal(6, r.WithSampleSize);
        Assert.Equal(100m, r.FillRateWithPercent);
    }

    [Fact]
    public void WhenNoIncentiveReachesTheTarget_TheBestSeenIsNamedAsShortOfIt()
    {
        var history = Many(3, 9).Concat(Many(6, 4, 20m)).Concat(Many(7, 3, 30m)).ToList();

        var r = Ask(history);

        Assert.Equal(30m, r.IncentiveAmount);
        Assert.False(r.MeetsTarget);
        Assert.Contains("the best seen is 70% filled", r.Summary);
        Assert.Contains("short of the 85% target", r.Summary);
    }

    [Fact]
    public void AnIncentiveThatDidNoBetterThanNone_IsNotRecommended()
    {
        var r = Ask(Many(10, 5).Concat(Many(4, 2, 15m)).ToList()); // 67% without, 67% with

        Assert.Equal(0m, r.IncentiveAmount);
        Assert.False(r.MeetsTarget);
        Assert.Contains("No incentive has helped similar shifts: 67% of 15 filled without one, and the best with one was 67%", r.Summary);
    }

    [Fact]
    public void TooFewOwnShifts_FallsBackToAllFacilities_ThenToTheRateCard()
    {
        var others = Many(5, 7).Concat(Many(9, 1, 20m)).ToList().Select(x => x with { FacilityId = Elsewhere }).ToList();
        var few = Many(2, 1);

        var agency = Ask(few.Concat(others).ToList());
        Assert.Equal(RecommendationBasisConstants.Agency, agency.Basis);
        Assert.Equal(20m, agency.IncentiveAmount);
        Assert.Contains("across all facilities", agency.Summary);
        Assert.DoesNotContain("Other", agency.Summary);

        var none = Ask(few);
        Assert.Equal(RecommendationBasisConstants.RateCard, none.Basis);
        Assert.Equal(0m, none.IncentiveAmount);
        Assert.Equal(3, none.SampleSize);
        Assert.Contains("The rate card applies", none.Summary);
    }

    [Fact]
    public void OwnShiftsWithoutAnyIncentiveHistory_FallBackToAllFacilitiesForTheAmount()
    {
        var own = Many(5, 7);
        var others = Many(10, 0, 30m).Select(x => x with { FacilityId = Elsewhere }).ToList();

        var r = Ask(own.Concat(others).ToList());

        Assert.Equal(RecommendationBasisConstants.Agency, r.Basis);
        Assert.Equal(30m, r.IncentiveAmount);
    }

    [Fact]
    public void OnlySimilarShiftsCount_AndPoolAndOpenShiftsDoNot()
    {
        var history = Many(2, 9).Concat(
        [
            Fact(true, 0m, discipline: DisciplineConstants.RespiratoryTherapist), Fact(true, 0m, type: ShiftTypeConstants.Night), Fact(true, 0m, leadHours: 5),
            Fact(true, 0m, pool: true), Fact(true) with { Status = ShiftStatusConstants.Open }, Fact(true) with { Status = ShiftStatusConstants.Cancelled },
        ]).ToList();

        var r = Ask(history);

        Assert.Equal(11, r.SampleSize); // 2 filled and 9 unfilled; nothing from the others
        Assert.Equal(RecommendationBasisConstants.RateCard, r.Basis); // no incentive history to quote
    }

    [Fact]
    public void ABandNeedsThreeShifts_ToBeQuoted()
    {
        var r = Ask(Many(5, 7).Concat(Many(2, 0, 25m)).ToList());

        Assert.Equal(RecommendationBasisConstants.RateCard, r.Basis); // 12 own shifts but no usable band, and nothing elsewhere
    }
}

public class RecommendationServiceTests : IDisposable
{
    private readonly Scenario _s = new();

    public RecommendationServiceTests() => _s.H.Clock.Set(new DateTime(2026, 10, 14, 18, 0, 0, DateTimeKind.Utc));

    public void Dispose() => _s.Dispose();

    private IRecommendationService Recommend => _s.H.Get<IRecommendationService>();

    private static RecommendationFilterModel Ask(DateTime? start = null)
        => new() { Discipline = DisciplineConstants.RegisteredNurse, Start = LocalDateTime.FromDateTime(start ?? new DateTime(2026, 10, 20, 7, 0, 0)) };

    private async Task AddHistory(int filled, int unfilled, decimal incentive)
    {
        for (var i = 0; i < filled + unfilled; i++)
        {
            var start = new DateTime(2026, 9, 1 + i, 12, 0, 0, DateTimeKind.Utc);
            _s.Context.Shift.Add(new Shift
            {
                FacilityId = _s.Facility.Id, FacilityUnitId = _s.Icu.Id, Discipline = DisciplineConstants.RegisteredNurse, StartTimestamp = start, EndTimestamp = start.AddHours(12),
                TimeZoneId = _s.Facility.TimeZoneId, ShiftType = ShiftTypeConstants.Day, UnpaidBreakMinutes = 30, BillRate = 100m, PayRate = 60m, IncentiveAmount = incentive,
                Status = i < filled ? ShiftStatusConstants.Completed : ShiftStatusConstants.Unfilled, PostedTimestamp = start.AddHours(-100), FilledTimestamp = i < filled ? start.AddHours(-90) : null,
                RequiredCertifications = [CertificationConstants.Bls],
            });
        }

        await _s.Context.SaveChangesAsync();
    }

    [Fact]
    public async Task ReadsTheFacilitysOwnHistory_FromTheLastNinetyDays()
    {
        await AddHistory(5, 7, 0m);
        await AddHistory(10, 0, 25m);
        _s.As(_s.FacilityManager);

        var r = await Recommend.GetIncentive(_s.Facility.Id, Ask());

        Assert.Equal(RecommendationBasisConstants.Facility, r.Basis);
        Assert.Equal(25m, r.IncentiveAmount);
        Assert.Equal(22, r.SampleSize);
    }

    [Fact]
    public async Task WithNoHistory_TheRateCardApplies()
    {
        _s.As(_s.FacilityManager);

        var r = await Recommend.GetIncentive(_s.Facility.Id, Ask());

        Assert.Equal(RecommendationBasisConstants.RateCard, r.Basis);
        Assert.Equal(0m, r.IncentiveAmount);
    }

    [Fact]
    public async Task OnlyThoseWhoPost_AskForAFacilitysRecommendation()
    {
        _s.As(_s.NurseUser);
        await Assert.ThrowsAsync<ForbiddenException>(() => Recommend.GetIncentive(_s.Facility.Id, Ask()));

        var elsewhere = new Facility { Name = "Elsewhere", TimeZoneId = "America/Chicago", State = "TX" };
        _s.Context.Facility.Add(elsewhere);
        await _s.Context.SaveChangesAsync();
        _s.As(_s.FacilityManager);
        await Assert.ThrowsAsync<EntityNotFoundException>(() => Recommend.GetIncentive(elsewhere.Id, Ask()));
    }
}
