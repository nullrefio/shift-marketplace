using NodaTime;
using NodaTime.Text;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.BusinessReview.Utilities;

/// <summary>The "yyyy-MM" month in a business review URL.</summary>
public static class BusinessReviewMonth
{
    public static bool TryParse(string? text, out LocalDate firstDay)
    {
        firstDay = default;
        if (string.IsNullOrEmpty(text) || text.Length != 7) return false;
        var result = LocalDatePattern.CreateWithInvariantCulture("yyyy-MM-dd").Parse(text + "-01");
        if (!result.Success) return false;
        firstDay = result.Value;
        return true;
    }

    public static string Format(LocalDate firstDay) => firstDay.ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture);

    public static string Label(LocalDate firstDay) => firstDay.ToString("MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture);
}
