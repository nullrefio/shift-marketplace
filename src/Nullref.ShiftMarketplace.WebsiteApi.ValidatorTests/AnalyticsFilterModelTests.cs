using Nullref.ShiftMarketplace.Domain.Types;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Models;

namespace Nullref.ShiftMarketplace.WebsiteApi.ValidatorTests;

public class AnalyticsFilterModelTests
{
    private static List<ValidationResult> Check(AnalyticsFilterModel model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    [Fact]
    public void AMonth_IsValid()
        => Assert.Empty(Check(new AnalyticsFilterModel { From = new NodaTime.LocalDate(2026, 10, 1), To = new NodaTime.LocalDate(2026, 10, 31) }));

    [Fact]
    public void ASingleDay_IsValid()
        => Assert.Empty(Check(new AnalyticsFilterModel { From = new NodaTime.LocalDate(2026, 10, 1), To = new NodaTime.LocalDate(2026, 10, 1) }));

    [Fact]
    public void AnEndBeforeTheStart_IsInvalid()
        => Assert.Contains(Check(new AnalyticsFilterModel { From = new NodaTime.LocalDate(2026, 10, 2), To = new NodaTime.LocalDate(2026, 10, 1) }), x => x.MemberNames.Contains(nameof(AnalyticsFilterModel.To)));

    [Fact]
    public void MoreThanFourHundredDays_IsInvalid()
        => Assert.Contains(Check(new AnalyticsFilterModel { From = new NodaTime.LocalDate(2025, 1, 1), To = new NodaTime.LocalDate(2026, 10, 1) }), x => x.MemberNames.Contains(nameof(AnalyticsFilterModel.To)));

    [Fact]
    public void AGroupByThatIsNotAnAnalyticsCut_IsInvalid()
        => Assert.NotEmpty(Check(new AnalyticsFilterModel { From = new NodaTime.LocalDate(2026, 10, 1), To = new NodaTime.LocalDate(2026, 10, 31), GroupBy = (AnalyticsGroupByConstants)99 }));
}
