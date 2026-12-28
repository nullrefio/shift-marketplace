using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Value.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.BusinessReview.Models;

/// <summary>A clinician who worked a lot of the facility's month.</summary>
[ReadOnly(true)]
public class ReviewClinicianModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid ClinicianId { get; internal set; }

    [Required]
    [MaxLength(ModelMaxLengthValues.PersonName)]
    public string Name { get; internal set; } = string.Empty;

    [Required]
    [EnumDataType(typeof(DisciplineConstants))]
    public DisciplineConstants Discipline { get; internal set; }

    [Required]
    public int Shifts { get; internal set; }

    [Required]
    public decimal Hours { get; internal set; }

    [Required]
    public bool IsFavorite { get; internal set; }
}

/// <summary>
/// One facility's month in one page: what was filled, what it cost, what it saved, how the budget stood, who worked most, how reliable the
/// agency was and where shifts went unfilled. Facility-safe: it carries the bill rate only, never what clinicians are paid. There is no
/// forecast section until the forecast exists (step 34).
/// </summary>
[ReadOnly(true)]
public class BusinessReviewModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid FacilityId { get; internal set; }

    [Required]
    [MaxLength(DbEntity.Facility.MaxLengthValues.Name)]
    public string FacilityName { get; internal set; } = string.Empty;

    /// <summary>The first day of the month reviewed.</summary>
    [Required]
    public LocalDate Month { get; internal set; }

    /// <summary>"October 2026".</summary>
    [Required]
    [MaxLength(40)]
    public string MonthLabel { get; internal set; } = string.Empty;

    /// <summary>The last day the figures cover: the month's end, or today for a month still running.</summary>
    [Required]
    public LocalDate CoversThrough { get; internal set; }

    [Required]
    public bool IsMonthInProgress { get; internal set; }

    [Required]
    public FillRateRowModel Fill { get; internal set; } = new();

    /// <summary>Hours billed and spend for the month. Margin is never filled in here.</summary>
    [Required]
    public FinancialRowModel Spend { get; internal set; } = new();

    public decimal? MedianHoursToFill { get; internal set; }

    [Required]
    public SavingsPeriodModel Savings { get; internal set; } = new();

    [Required]
    public List<DisciplineConstants> DisciplinesWithoutBaseline { get; internal set; } = [];

    [Required]
    public List<BudgetLineModel> Budget { get; internal set; } = [];

    [Required]
    public List<ReviewClinicianModel> TopClinicians { get; internal set; } = [];

    [Required]
    public ReliabilityRowModel Reliability { get; internal set; } = new();

    [Required]
    public UnmetDemandReportModel UnmetDemand { get; internal set; } = new();

    /// <summary>The biggest gaps in plain words, for the page, the PDF and the email.</summary>
    [Required]
    public List<string> UnmetHighlights { get; internal set; } = [];
}

/// <summary>Who got the email.</summary>
[ReadOnly(true)]
public class BusinessReviewEmailModel : AbstractValidatableModel, IModel
{
    [Required]
    public int Recipients { get; internal set; }

    [Required]
    [MaxLength(40)]
    public string MonthLabel { get; internal set; } = string.Empty;
}

/// <summary>A generated PDF download.</summary>
[ReadOnly(true)]
public class ReviewPdfModel : AbstractValidatableModel, IModel
{
    [Required]
    [MaxLength(200)]
    public string FileName { get; internal set; } = string.Empty;

    [Required]
    public byte[] Content { get; internal set; } = [];
}
