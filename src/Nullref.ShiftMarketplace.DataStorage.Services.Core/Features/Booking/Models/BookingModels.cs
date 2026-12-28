using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Paging.Models;
using NodaTime;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Models;

/// <summary>A clinician booked onto a shift. Times are wall-clock in <see cref="TimeZoneId"/>.</summary>
[ReadOnly(true)]
public class BookingModel : AbstractValidatableModel, IModel
{
    [Required]
    [Sortable(MappedField = nameof(DbEntity.Booking.Id), AppendLast = true)]
    public Guid BookingId { get; internal set; }

    [Required]
    public Guid ShiftId { get; internal set; }

    [Required]
    public Guid ClinicianId { get; internal set; }

    [Required]
    [MaxLength(ModelMaxLengthValues.PersonName)]
    public string ClinicianName { get; internal set; } = string.Empty;

    [Required]
    [EnumDataType(typeof(BookingStatusConstants))]
    [Sortable]
    public BookingStatusConstants Status { get; internal set; }

    [Required]
    [MaxLength(DbEntity.Facility.MaxLengthValues.Name)]
    public string FacilityName { get; internal set; } = string.Empty;

    [Required]
    [MaxLength(DbEntity.FacilityUnit.MaxLengthValues.Name)]
    public string UnitName { get; internal set; } = string.Empty;

    [Required]
    [EnumDataType(typeof(DisciplineConstants))]
    public DisciplineConstants Discipline { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    [Sortable(MappedEntity = nameof(DbEntity.Booking.Shift), MappedField = nameof(DbEntity.Shift.StartTimestamp), IsDefault = true, IsDefaultAsc = false)]
    public LocalDateTime Start { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    public LocalDateTime End { get; internal set; }

    [Required]
    [MaxLength(DbEntity.Shift.MaxLengthValues.TimeZoneId)]
    public string TimeZoneId { get; internal set; } = string.Empty;

    /// <summary>Null for a facility user (they never see what the clinician is paid).</summary>
    public decimal? PayRate { get; internal set; }

    /// <summary>Null for a clinician (they never see what the facility is billed).</summary>
    public decimal? BillRate { get; internal set; }

    [Required]
    public decimal IncentiveAmount { get; internal set; }

    [LocalDateTimeRange]
    public LocalDateTime? CheckIn { get; internal set; }

    [LocalDateTimeRange]
    public LocalDateTime? CheckOut { get; internal set; }

    /// <summary>The facility's cancellation fee, shown to the facility and agency staff only.</summary>
    public decimal? CancellationFeeAmount { get; internal set; }

    [EnumDataType(typeof(CancellationReasonConstants))]
    public CancellationReasonConstants? CancellationReason { get; internal set; }

    [Required]
    public Guid FacilityId { get; internal set; }

    /// <summary>Where to go and what to bring. Shown to the clinician and the facility.</summary>
    [MaxLength(DbEntity.FacilityUnit.MaxLengthValues.ArrivalInstructions)]
    public string? ArrivalInstructions { get; internal set; }

    [MaxLength(DbEntity.FacilityUnit.MaxLengthValues.ParkingNotes)]
    public string? ParkingNotes { get; internal set; }

    [MaxLength(DbEntity.FacilityUnit.MaxLengthValues.ReportToName)]
    public string? ReportToName { get; internal set; }

    [MaxLength(DbEntity.FacilityUnit.MaxLengthValues.ReportToPhone)]
    public string? ReportToPhone { get; internal set; }

    /// <summary>True for an upcoming booking at a facility where the clinician has not yet completed a shift.</summary>
    [Required]
    public bool NeedsOrientation { get; internal set; }

    /// <summary>The facility's orientation note, only while <see cref="NeedsOrientation"/> is true.</summary>
    [MaxLength(DbEntity.Facility.MaxLengthValues.OrientationNote)]
    public string? OrientationNote { get; internal set; }

    /// <summary>Where the facility is and how close a clinician has to be to check in without confirming (step 39). Null coordinates mean the distance is not checked.</summary>
    public double? FacilityLatitude { get; internal set; }

    public double? FacilityLongitude { get; internal set; }

    [Required]
    public int GeofenceRadiusMeters { get; internal set; }

    /// <summary>How far from the facility the clinician was when they checked in, in meters. Null when no location was shared.</summary>
    public int? CheckInDistanceMeters { get; internal set; }

    public int? CheckOutDistanceMeters { get; internal set; }

    /// <summary>True when the clinician went on after being told they were outside the radius.</summary>
    [Required]
    public bool OutsideGeofence { get; internal set; }

    /// <summary>True once the facility (or the 48 hour sweep) confirmed the hours.</summary>
    [Required]
    public bool IsSignedOff { get; internal set; }

    /// <summary>The hours the facility signed off when they differ from the shift's own times.</summary>
    [LocalDateTimeRange]
    public LocalDateTime? AdjustedStart { get; internal set; }

    [LocalDateTimeRange]
    public LocalDateTime? AdjustedEnd { get; internal set; }

    [MaxLength(DbEntity.Booking.MaxLengthValues.SignOffNote)]
    public string? SignOffNote { get; internal set; }
}

/// <summary>Where the clinician is when they check in or out. Both parts are optional: someone who does not share a location can still check in.</summary>
public class SaveCheckPointModel : IValidatableObject, IModel
{
    public double? Latitude { get; set; }

    public double? Longitude { get; set; }

    /// <summary>The clinician saw "you're N from the facility" and chose to go on.</summary>
    [Required]
    public bool AcceptOutside { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if ((Latitude is null) != (Longitude is null))
            yield return new ValidationResult("Give both parts of the location or neither.", [nameof(Latitude)]);
        if (Latitude is < -90 or > 90)
            yield return new ValidationResult("The latitude is not on the map.", [nameof(Latitude)]);
        if (Longitude is < -180 or > 180)
            yield return new ValidationResult("The longitude is not on the map.", [nameof(Longitude)]);
    }
}

/// <summary>A clinician's request for a request-mode shift, as the facility reviews it.</summary>
[ReadOnly(true)]
public class ShiftRequestModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid RequestId { get; internal set; }

    [Required]
    public Guid ShiftId { get; internal set; }

    [Required]
    public Guid ClinicianId { get; internal set; }

    [Required]
    [MaxLength(ModelMaxLengthValues.PersonName)]
    public string ClinicianName { get; internal set; } = string.Empty;

    [Required]
    [EnumDataType(typeof(ShiftRequestStatusConstants))]
    public ShiftRequestStatusConstants Status { get; internal set; }

    [MaxLength(DbEntity.ShiftRequest.MaxLengthValues.Note)]
    public string? Note { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    public LocalDateTime Requested { get; internal set; }

    [Required]
    public bool IsFavorite { get; internal set; }

    [Required]
    public decimal ReliabilityScore { get; internal set; }

    public int? YearsInUnit { get; internal set; }

    public double? DistanceMiles { get; internal set; }

    /// <summary>Re-checked when the list is read: false means the clinician no longer meets a requirement.</summary>
    [Required]
    public bool StillEligible { get; internal set; }

    /// <summary>1 is the first choice: favourites, then reliability, then experience in the unit, then who asked first.</summary>
    [Required]
    public int Rank { get; internal set; }
}

public class RequestShiftModel : IValidatableObject, IModel
{
    [MaxLength(DbEntity.ShiftRequest.MaxLengthValues.Note)]
    [AutoTrim]
    public string? Note { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext) => [];
}

public class CancelBookingModel : IValidatableObject, IModel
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

/// <summary>Paging for a clinician's own bookings (newest first by default).</summary>
public class BookingFilterModel : ListFilterModel
{
}
