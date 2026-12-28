using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Forecast.Models;

/// <summary>Expected shifts for one unit type, shift type and day. Low and High are the middle half of what recent weeks showed (p25 and p75).</summary>
[ReadOnly(true)]
public class ForecastRowModel : AbstractValidatableModel, IModel
{
    [Required]
    [EnumDataType(typeof(UnitTypeConstants))]
    public UnitTypeConstants UnitType { get; internal set; }

    [Required]
    [EnumDataType(typeof(ShiftTypeConstants))]
    public ShiftTypeConstants ShiftType { get; internal set; }

    [Required]
    public LocalDate Date { get; internal set; }

    [Required]
    [EnumDataType(typeof(DayOfWeekConstants))]
    public DayOfWeekConstants DayOfWeek { get; internal set; }

    [Required]
    public decimal Expected { get; internal set; }

    [Required]
    public int Low { get; internal set; }

    [Required]
    public int High { get; internal set; }
}

[ReadOnly(true)]
public class ForecastWeekModel : AbstractValidatableModel, IModel
{
    /// <summary>The Monday of the week.</summary>
    [Required]
    public LocalDate WeekStart { get; internal set; }

    [Required]
    public decimal ExpectedShifts { get; internal set; }

    [Required]
    public List<ForecastRowModel> Rows { get; internal set; } = [];
}

/// <summary>What a facility can expect to need over the next four weeks.</summary>
[ReadOnly(true)]
public class FacilityForecastModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid FacilityId { get; internal set; }

    [Required]
    public LocalDate AsOf { get; internal set; }

    /// <summary>Weeks of the facility's own history the forecast rests on (up to 12).</summary>
    [Required]
    public int HistoryWeeks { get; internal set; }

    /// <summary>True when the same weeks last year were available and counted in.</summary>
    [Required]
    public bool UsesLastYear { get; internal set; }

    [Required]
    public List<ForecastWeekModel> Weeks { get; internal set; } = [];
}

/// <summary>Expected demand for one discipline and shift type in a week, against what the clinician pool has recently filled.</summary>
[ReadOnly(true)]
public class AgencyForecastRowModel : AbstractValidatableModel, IModel
{
    [Required]
    [EnumDataType(typeof(DisciplineConstants))]
    public DisciplineConstants Discipline { get; internal set; }

    [Required]
    [EnumDataType(typeof(ShiftTypeConstants))]
    public ShiftTypeConstants ShiftType { get; internal set; }

    [Required]
    public decimal Expected { get; internal set; }

    [Required]
    public int Low { get; internal set; }

    [Required]
    public int High { get; internal set; }

    /// <summary>The most shifts of this kind the pool filled in any one of the last 12 weeks.</summary>
    [Required]
    public int Capacity { get; internal set; }

    /// <summary>Expected demand above that capacity, in whole shifts; zero when the pool has coped with as much.</summary>
    [Required]
    public int Shortfall { get; internal set; }
}

[ReadOnly(true)]
public class AgencyForecastWeekModel : AbstractValidatableModel, IModel
{
    [Required]
    public LocalDate WeekStart { get; internal set; }

    [Required]
    public int Shortfall { get; internal set; }

    [Required]
    public List<AgencyForecastRowModel> Rows { get; internal set; } = [];
}

/// <summary>Forecast demand against clinician supply across every facility, week by week.</summary>
[ReadOnly(true)]
public class AgencyForecastModel : AbstractValidatableModel, IModel
{
    [Required]
    public LocalDate AsOf { get; internal set; }

    [Required]
    public int HistoryWeeks { get; internal set; }

    [Required]
    public bool UsesLastYear { get; internal set; }

    [Required]
    public List<AgencyForecastWeekModel> Weeks { get; internal set; } = [];
}
