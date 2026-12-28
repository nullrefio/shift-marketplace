using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Facility.Models;

/// <summary>A client facility: where shifts are worked, in which time zone, how they are claimed and how late cancellations are treated.</summary>
[ReadOnly(true)]
public class FacilityModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid FacilityId { get; internal set; }

    [Required]
    [MaxLength(DbEntity.Facility.MaxLengthValues.Name)]
    public string Name { get; internal set; } = string.Empty;

    [Required]
    [MaxLength(DbEntity.Facility.MaxLengthValues.TimeZoneId)]
    public string TimeZoneId { get; internal set; } = string.Empty;

    [MaxLength(DbEntity.Facility.MaxLengthValues.AddressLine1)]
    public string? AddressLine1 { get; internal set; }

    [MaxLength(DbEntity.Facility.MaxLengthValues.City)]
    public string? City { get; internal set; }

    [MaxLength(DbEntity.Facility.MaxLengthValues.State)]
    public string? State { get; internal set; }

    [MaxLength(DbEntity.Facility.MaxLengthValues.PostalCode)]
    public string? PostalCode { get; internal set; }

    public double? Latitude { get; internal set; }

    public double? Longitude { get; internal set; }

    [MaxLength(DbEntity.Facility.MaxLengthValues.ContactEmail)]
    public string? ContactEmail { get; internal set; }

    [Required]
    [EnumDataType(typeof(ClaimModeConstants))]
    public ClaimModeConstants ClaimMode { get; internal set; }

    [Required]
    public int ClinicianCancelWindowHours { get; internal set; }

    /// <summary>True when a shift swap between clinicians has to be approved by the facility.</summary>
    [Required]
    public bool SwapNeedsApproval { get; internal set; }

    /// <summary>Shown to a clinician working here for the first time.</summary>
    [MaxLength(DbEntity.Facility.MaxLengthValues.OrientationNote)]
    public string? OrientationNote { get; internal set; }

    /// <summary>How close a clinician has to be to check in without being asked to confirm, in meters.</summary>
    [Required]
    public int GeofenceRadiusMeters { get; internal set; }

    [Required]
    public int FacilityCancelWindowHours { get; internal set; }

    [Required]
    public decimal FacilityCancelFeeAmount { get; internal set; }

    [Required]
    public int LateCheckInGraceMinutes { get; internal set; }

    [Required]
    public bool IsActive { get; internal set; }
}

/// <summary>Create or update a facility.</summary>
public class SaveFacilityModel : IValidatableObject, IModel
{
    [Required]
    [MaxLength(DbEntity.Facility.MaxLengthValues.Name)]
    [AutoTrim]
    public string Name { get; set; } = string.Empty;

    /// <summary>IANA zone id, e.g. America/Chicago.</summary>
    [Required]
    [MaxLength(DbEntity.Facility.MaxLengthValues.TimeZoneId)]
    [AutoTrim]
    public string TimeZoneId { get; set; } = string.Empty;

    [MaxLength(DbEntity.Facility.MaxLengthValues.AddressLine1)]
    [AutoTrim]
    public string? AddressLine1 { get; set; }

    [MaxLength(DbEntity.Facility.MaxLengthValues.City)]
    [AutoTrim]
    public string? City { get; set; }

    /// <summary>Two-letter state code. Required: the state whose license a clinician needs for this facility's shifts.</summary>
    [Required]
    [MaxLength(DbEntity.Facility.MaxLengthValues.State)]
    [AutoTrim]
    public string State { get; set; } = string.Empty;

    [MaxLength(DbEntity.Facility.MaxLengthValues.PostalCode)]
    [AutoTrim]
    public string? PostalCode { get; set; }

    [Range(-90, 90)]
    public double? Latitude { get; set; }

    [Range(-180, 180)]
    public double? Longitude { get; set; }

    [EmailAddress]
    [MaxLength(DbEntity.Facility.MaxLengthValues.ContactEmail)]
    [AutoTrim]
    public string? ContactEmail { get; set; }

    [Required]
    [EnumDataType(typeof(ClaimModeConstants))]
    public ClaimModeConstants ClaimMode { get; set; } = ClaimModeConstants.Request;

    [Required]
    [Range(0, 720)]
    public int ClinicianCancelWindowHours { get; set; } = 24;

    [Required]
    public bool SwapNeedsApproval { get; set; }

    [MaxLength(DbEntity.Facility.MaxLengthValues.OrientationNote)]
    [AutoTrim]
    public string? OrientationNote { get; set; }

    [Required]
    [Range(DbEntity.Facility.MaxLengthValues.MinGeofenceMeters, DbEntity.Facility.MaxLengthValues.MaxGeofenceMeters)]
    public int GeofenceRadiusMeters { get; set; } = DbEntity.Facility.MaxLengthValues.DefaultGeofenceMeters;

    [Required]
    [Range(0, 720)]
    public int FacilityCancelWindowHours { get; set; } = 24;

    [Required]
    [Range(0, 100000)]
    public decimal FacilityCancelFeeAmount { get; set; }

    [Required]
    [Range(0, 240)]
    public int LateCheckInGraceMinutes { get; set; } = 15;

    [Required]
    public bool IsActive { get; set; } = true;

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (DateTimeZoneProviders.Tzdb.GetZoneOrNull(TimeZoneId) is null)
            yield return new ValidationResult("That is not a known IANA time zone.", [nameof(TimeZoneId)]);

        if (State.Length != 2)
            yield return new ValidationResult("Use the two-letter state code.", [nameof(State)]);

        if (ClaimMode == ClaimModeConstants.Unknown)
            yield return new ValidationResult("Choose a claim mode.", [nameof(ClaimMode)]);

        if ((Latitude is null) != (Longitude is null))
            yield return new ValidationResult("Give both coordinates or neither.", [nameof(Latitude)]);
    }
}

[ReadOnly(true)]
public class FacilityUnitModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid FacilityUnitId { get; internal set; }

    [Required]
    public Guid FacilityId { get; internal set; }

    [Required]
    [MaxLength(DbEntity.FacilityUnit.MaxLengthValues.Name)]
    public string Name { get; internal set; } = string.Empty;

    [Required]
    [EnumDataType(typeof(UnitTypeConstants))]
    public UnitTypeConstants UnitType { get; internal set; }

    [Required]
    public bool IsActive { get; internal set; }

    [MaxLength(DbEntity.FacilityUnit.MaxLengthValues.ArrivalInstructions)]
    public string? ArrivalInstructions { get; internal set; }

    [MaxLength(DbEntity.FacilityUnit.MaxLengthValues.ParkingNotes)]
    public string? ParkingNotes { get; internal set; }

    [MaxLength(DbEntity.FacilityUnit.MaxLengthValues.ReportToName)]
    public string? ReportToName { get; internal set; }

    [MaxLength(DbEntity.FacilityUnit.MaxLengthValues.ReportToPhone)]
    public string? ReportToPhone { get; internal set; }
}

public class SaveFacilityUnitModel : IValidatableObject, IModel
{
    [Required]
    [MaxLength(DbEntity.FacilityUnit.MaxLengthValues.Name)]
    [AutoTrim]
    public string Name { get; set; } = string.Empty;

    [Required]
    [EnumDataType(typeof(UnitTypeConstants))]
    public UnitTypeConstants UnitType { get; set; }

    [Required]
    public bool IsActive { get; set; } = true;

    /// <summary>Where to go and what to bring; shown on the booked shift and in the confirmation.</summary>
    [MaxLength(DbEntity.FacilityUnit.MaxLengthValues.ArrivalInstructions)]
    [AutoTrim]
    public string? ArrivalInstructions { get; set; }

    [MaxLength(DbEntity.FacilityUnit.MaxLengthValues.ParkingNotes)]
    [AutoTrim]
    public string? ParkingNotes { get; set; }

    [MaxLength(DbEntity.FacilityUnit.MaxLengthValues.ReportToName)]
    [AutoTrim]
    public string? ReportToName { get; set; }

    [MaxLength(DbEntity.FacilityUnit.MaxLengthValues.ReportToPhone)]
    [AutoTrim]
    public string? ReportToPhone { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (UnitType == UnitTypeConstants.Unknown)
            yield return new ValidationResult("Choose a unit type.", [nameof(UnitType)]);
    }
}
