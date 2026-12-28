using NodaTime;
using Nullref.ShiftMarketplace.Domain.Types;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Value.Models;

namespace Nullref.ShiftMarketplace.WebsiteApi.ValidatorTests;

public class ValueModelTests
{
    private static List<ValidationResult> Check(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    private static SaveBaselineModel Baseline(string label = "Agency rate") => new() { Discipline = DisciplineConstants.RegisteredNurse, EffectiveFrom = new LocalDate(2026, 1, 1), HourlyCost = 120m, Label = label };

    [Fact]
    public void ABaseline_IsValid() => Assert.Empty(Check(Baseline()));

    [Fact]
    public void ABaseline_NeedsADiscipline_ACostAboveZero_AndALabel()
    {
        var model = Baseline();
        model.HourlyCost = 0m;
        model.Label = "  ";
        Assert.Contains(nameof(SaveBaselineModel.HourlyCost), Check(model).SelectMany(x => x.MemberNames));

        // Property checks run first; the model's own rules run once they pass.
        var rules = Baseline();
        rules.Discipline = DisciplineConstants.Unknown;
        Assert.Contains(nameof(SaveBaselineModel.Discipline), Check(rules).SelectMany(x => x.MemberNames));
        Assert.Contains(nameof(SaveBaselineModel.Label), Check(Baseline("  ")).SelectMany(x => x.MemberNames));
    }

    [Fact]
    public void ABaselineLabel_IsLimitedTo60Characters()
    {
        var model = Baseline();
        model.Label = new string('x', 61);

        Assert.Contains(Check(model), x => x.MemberNames.Contains(nameof(SaveBaselineModel.Label)));
    }

    [Fact]
    public void ABudget_CannotBeNegative_ButZeroIsAllowed()
    {
        Assert.Empty(Check(new SaveBudgetModel { Month = new LocalDate(2026, 10, 1), Amount = 0m }));
        Assert.Contains(Check(new SaveBudgetModel { Month = new LocalDate(2026, 10, 1), Amount = -1m }), x => x.MemberNames.Contains(nameof(SaveBudgetModel.Amount)));
    }

    [Fact]
    public void ABudgetCheck_MustEndAfterItStarts_AndCoverAtLeastOneShift()
    {
        var check = new BudgetCheckFilterModel { FacilityUnitId = Guid.NewGuid(), Discipline = DisciplineConstants.RegisteredNurse, Start = new LocalDateTime(2026, 10, 20, 19, 0), End = new LocalDateTime(2026, 10, 20, 7, 0) };
        Assert.Contains(nameof(BudgetCheckFilterModel.End), Check(check).SelectMany(x => x.MemberNames));

        check.Shifts = 0;
        Assert.Contains(nameof(BudgetCheckFilterModel.Shifts), Check(check).SelectMany(x => x.MemberNames));
    }
}
