namespace Nullref.ShiftMarketplace.Domain.Types;

/// <summary>
/// The role on an <c>app_user</c>. A role maps to a fixed set of <see cref="PermissionConstants"/> (see <c>RolePermissions</c> in
/// Infrastructure). Stored as its underlying <c>int</c>; the values are contractual: append, never renumber or reuse.
/// </summary>
public enum UserRoleConstants
{
    [Display(Name = "Unknown")]
    Unknown = 0,

    [Display(Name = "Admin")]
    [Description("Agency administrator: everything, including accounts.")]
    Admin = 1,

    [Display(Name = "Scheduler")]
    [Description("Agency staff who post and fill shifts for facilities.")]
    Scheduler = 2,

    [Display(Name = "Account manager")]
    [Description("Agency staff who manage facilities, clinicians and rate cards.")]
    AccountManager = 3,

    [Display(Name = "Viewer")]
    [Description("Agency staff with read-only access, including rates.")]
    Viewer = 4,

    [Display(Name = "Facility manager")]
    [Description("Facility user: posts shifts, reviews requests, manages favourites; sees bill rates, never pay rates.")]
    FacilityManager = 5,

    [Display(Name = "Facility scheduler")]
    [Description("Facility user: posts shifts and reviews requests; sees bill rates, never pay rates.")]
    FacilityScheduler = 6,

    [Display(Name = "Clinician")]
    [Description("Sees only shifts they are eligible for and their own bookings; never sees bill rates.")]
    Clinician = 7,
}
