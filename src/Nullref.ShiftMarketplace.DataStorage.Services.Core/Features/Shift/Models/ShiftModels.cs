using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Paging.Models;
using NodaTime;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Models;

/// <summary>
/// One shift. <see cref="Start"/> and <see cref="End"/> are wall-clock times in <see cref="TimeZoneId"/> (the facility's zone when it was
/// posted). <see cref="BillRate"/> is null for a caller without <c>BillRateView</c> (clinicians); <see cref="PayRate"/> is null for one
/// without <c>PayRateView</c> (facility users).
/// </summary>
[ReadOnly(true)]
public class ShiftModel : AbstractValidatableModel, IModel
{
    [Required]
    [Sortable(MappedField = nameof(DbEntity.Shift.Id), AppendLast = true)]
    public Guid ShiftId { get; internal set; }

    [Required]
    public Guid FacilityId { get; internal set; }

    [Required]
    [MaxLength(DbEntity.Facility.MaxLengthValues.Name)]
    public string FacilityName { get; internal set; } = string.Empty;

    [MaxLength(DbEntity.Facility.MaxLengthValues.State)]
    public string? State { get; internal set; }

    [Required]
    public Guid FacilityUnitId { get; internal set; }

    [Required]
    [MaxLength(DbEntity.FacilityUnit.MaxLengthValues.Name)]
    public string UnitName { get; internal set; } = string.Empty;

    [Required]
    [EnumDataType(typeof(UnitTypeConstants))]
    public UnitTypeConstants UnitType { get; internal set; }

    [Required]
    [EnumDataType(typeof(DisciplineConstants))]
    public DisciplineConstants Discipline { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    [Sortable(MappedField = nameof(DbEntity.Shift.StartTimestamp), IsDefault = true, IsDefaultAsc = false)]
    public LocalDateTime Start { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    public LocalDateTime End { get; internal set; }

    [Required]
    [MaxLength(DbEntity.Shift.MaxLengthValues.TimeZoneId)]
    public string TimeZoneId { get; internal set; } = string.Empty;

    [Required]
    [EnumDataType(typeof(ShiftTypeConstants))]
    public ShiftTypeConstants ShiftType { get; internal set; }

    [Required]
    public int UnpaidBreakMinutes { get; internal set; }

    /// <summary>Elapsed minutes on the timeline minus the unpaid break (a daylight-saving night is 11 or 13 hours, not 12).</summary>
    [Required]
    public int PaidMinutes { get; internal set; }

    [Required]
    public List<CertificationConstants> RequiredCertifications { get; internal set; } = [];

    [Required]
    public int MinimumUnitExperienceYears { get; internal set; }

    public decimal? BillRate { get; internal set; }

    public decimal? PayRate { get; internal set; }

    /// <summary>A visible add-on, never a hidden change to the base rate (decision D8).</summary>
    [Required]
    public decimal IncentiveAmount { get; internal set; }

    [MaxLength(DbEntity.Shift.MaxLengthValues.IncentiveNote)]
    public string? IncentiveNote { get; internal set; }

    [Required]
    [EnumDataType(typeof(ClaimModeConstants))]
    public ClaimModeConstants ClaimMode { get; internal set; }

    [Required]
    [EnumDataType(typeof(ShiftStatusConstants))]
    [Sortable]
    public ShiftStatusConstants Status { get; internal set; }

    [MaxLength(DbEntity.Shift.MaxLengthValues.Notes)]
    public string? Notes { get; internal set; }

    /// <summary>Where the facility is (a ZIP centroid), for the map. Null when the facility has no location.</summary>
    public double? FacilityLatitude { get; internal set; }

    public double? FacilityLongitude { get; internal set; }

    /// <summary>Clinician-side lists only: miles from the clinician's home, when both locations are known.</summary>
    public double? DistanceMiles { get; internal set; }

    /// <summary>Clinician-side lists only: the facility has this clinician on its favourites.</summary>
    public bool? IsFavorite { get; internal set; }

    /// <summary>Clinician-side lists only: the clinician has starred this facility.</summary>
    public bool? IsFavoriteFacility { get; internal set; }

    /// <summary>Clinician-side lists only: this clinician's own request on a request-mode shift.</summary>
    [EnumDataType(typeof(ShiftRequestStatusConstants))]
    public ShiftRequestStatusConstants? MyRequestStatus { get; internal set; }

    /// <summary>Facility and staff views: the active booking (the id a rating or check-in refers to).</summary>
    public Guid? BookingId { get; internal set; }

    /// <summary>Facility and staff views: the clinician currently booked.</summary>
    public Guid? BookedClinicianId { get; internal set; }

    [MaxLength(201)]
    public string? BookedClinicianName { get; internal set; }

    /// <summary>Facility and staff views: the booked clinician is working here for the first time.</summary>
    public bool? NeedsOrientation { get; internal set; }

    /// <summary>Facility and staff views: pending requests on a request-mode shift.</summary>
    public int? PendingRequestCount { get; internal set; }
}

/// <summary>Post one shift. Times are facility-local wall-clock times; an end at or before the start means it ends the next day.</summary>
public class SaveShiftModel : IValidatableObject, IModel
{
    [Required]
    public Guid FacilityId { get; set; }

    [Required]
    public Guid FacilityUnitId { get; set; }

    [Required]
    [EnumDataType(typeof(DisciplineConstants))]
    public DisciplineConstants Discipline { get; set; }

    [Required]
    [LocalDateTimeRange]
    public LocalDateTime Start { get; set; }

    [Required]
    [LocalDateTimeRange]
    public LocalDateTime End { get; set; }

    [Required]
    [Range(0, 240)]
    public int UnpaidBreakMinutes { get; set; }

    /// <summary>Null takes the unit type's defaults (<c>UnitCertificationDefaults</c>); an empty list requires none.</summary>
    public List<CertificationConstants>? RequiredCertifications { get; set; }

    [Required]
    [Range(0, 60)]
    public int MinimumUnitExperienceYears { get; set; }

    /// <summary>Agency staff only: override the rate card's bill rate. Facility users cannot set rates.</summary>
    [Range(0.01, 10000)]
    public decimal? BillRate { get; set; }

    /// <summary>Agency staff only: override the rate card's pay rate.</summary>
    [Range(0.01, 10000)]
    public decimal? PayRate { get; set; }

    [Required]
    [Range(0, 10000)]
    public decimal IncentiveAmount { get; set; }

    [MaxLength(DbEntity.Shift.MaxLengthValues.IncentiveNote)]
    [AutoTrim]
    public string? IncentiveNote { get; set; }

    [MaxLength(DbEntity.Shift.MaxLengthValues.Notes)]
    [AutoTrim]
    public string? Notes { get; set; }

    /// <summary>Open it for clinicians immediately (queues the notification fan-out). Otherwise it stays a draft.</summary>
    [Required]
    public bool Post { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (Discipline == DisciplineConstants.Unknown)
            yield return new ValidationResult("Choose a discipline.", [nameof(Discipline)]);
        if ((BillRate is null) != (PayRate is null))
            yield return new ValidationResult("Give both rates or neither.", [nameof(BillRate)]);
        if (BillRate is not null && PayRate > BillRate)
            yield return new ValidationResult("The pay rate cannot be higher than the bill rate.", [nameof(PayRate)]);
        if (IncentiveAmount > 0 && string.IsNullOrWhiteSpace(IncentiveNote))
            yield return new ValidationResult("Say what the incentive is for.", [nameof(IncentiveNote)]);
    }
}

/// <summary>Post the same shift on several days, optionally with several positions each (the weekly grid).</summary>
public class BulkCreateShiftModel : IValidatableObject, IModel
{
    public const int MaxShifts = 100;

    [Required]
    public Guid FacilityId { get; set; }

    [Required]
    public Guid FacilityUnitId { get; set; }

    [Required]
    [EnumDataType(typeof(DisciplineConstants))]
    public DisciplineConstants Discipline { get; set; }

    [Required]
    [MinLength(1)]
    public List<LocalDate> Days { get; set; } = [];

    [Required]
    public LocalTime StartTime { get; set; }

    /// <summary>An end at or before the start means the shift ends the next day.</summary>
    [Required]
    public LocalTime EndTime { get; set; }

    [Required]
    [Range(1, 20)]
    public int Positions { get; set; } = 1;

    [Required]
    [Range(0, 240)]
    public int UnpaidBreakMinutes { get; set; }

    public List<CertificationConstants>? RequiredCertifications { get; set; }

    [Required]
    [Range(0, 60)]
    public int MinimumUnitExperienceYears { get; set; }

    [Required]
    [Range(0, 10000)]
    public decimal IncentiveAmount { get; set; }

    [MaxLength(DbEntity.Shift.MaxLengthValues.IncentiveNote)]
    [AutoTrim]
    public string? IncentiveNote { get; set; }

    [Required]
    public bool Post { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (Discipline == DisciplineConstants.Unknown)
            yield return new ValidationResult("Choose a discipline.", [nameof(Discipline)]);
        if (Days.Count * Positions > MaxShifts)
            yield return new ValidationResult($"At most {MaxShifts} shifts at a time.", [nameof(Days)]);
        if (IncentiveAmount > 0 && string.IsNullOrWhiteSpace(IncentiveNote))
            yield return new ValidationResult("Say what the incentive is for.", [nameof(IncentiveNote)]);
    }
}

public class AddIncentiveModel : IValidatableObject, IModel
{
    [Required]
    [Range(0.01, 10000)]
    public decimal IncentiveAmount { get; set; }

    [Required]
    [MaxLength(DbEntity.Shift.MaxLengthValues.IncentiveNote)]
    [AutoTrim]
    public string IncentiveNote { get; set; } = string.Empty;

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext) => [];
}

public class CancelShiftModel : IValidatableObject, IModel
{
    [Required]
    [EnumDataType(typeof(CancellationReasonConstants))]
    public CancellationReasonConstants Reason { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (Reason == CancellationReasonConstants.Unknown)
            yield return new ValidationResult("Choose a reason.", [nameof(Reason)]);
    }
}

/// <summary>Filter for the facility's fill board and the staff list.</summary>
public class ShiftFilterModel : ListFilterModel, IValidatableObject
{
    public Guid? FacilityId { get; set; }

    [EnumDataType(typeof(ShiftStatusConstants))]
    public ShiftStatusConstants? Status { get; set; }

    [EnumDataType(typeof(DisciplineConstants))]
    public DisciplineConstants? Discipline { get; set; }

    [LocalDateRange]
    public LocalDate? From { get; set; }

    [LocalDateRange]
    public LocalDate? To { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext) => [];
}
