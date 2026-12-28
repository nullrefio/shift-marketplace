namespace Nullref.ShiftMarketplace.Domain.Types;

/// <summary>
/// What a caller may do (standards.md section 21). Enforced at the controller with <c>[HasPermission]</c> and again, for facility and
/// ownership scope, in the service. Adding one takes an enum value here and a category case in <see cref="PermissionCategoryExtensions"/>.
/// Stored nowhere - roles map to permissions in code.
/// </summary>
public enum PermissionConstants
{
    [Display(Name = "Unknown")]
    Unknown = 0,

    [Display(Name = "View users")]
    UserView = 1,

    [Display(Name = "Manage users")]
    UserManage = 2,

    [Display(Name = "View facilities")]
    FacilityView = 3,

    [Display(Name = "Manage facilities")]
    FacilityManage = 4,

    [Display(Name = "View clinicians")]
    ClinicianView = 5,

    [Display(Name = "Manage clinicians")]
    ClinicianManage = 6,

    [Display(Name = "Manage rate cards")]
    RateCardManage = 7,

    [Display(Name = "View pay rates")]
    PayRateView = 8,

    [Display(Name = "View bill rates")]
    BillRateView = 9,

    [Display(Name = "View shifts")]
    ShiftView = 10,

    [Display(Name = "Post and manage shifts")]
    ShiftPost = 11,

    [Display(Name = "Claim shifts and manage own bookings")]
    ShiftClaim = 12,

    [Display(Name = "Review shift requests")]
    RequestReview = 13,

    [Display(Name = "Manage favourites and blocks")]
    FavoriteManage = 14,

    [Display(Name = "Rate shifts")]
    RatingSubmit = 15,

    [Display(Name = "See why a clinician was or was not offered a shift")]
    EligibilityExplain = 16,

    [Display(Name = "View the notification log")]
    NotificationLogView = 17,

    [Display(Name = "Change notification kill switches")]
    NotificationSettingsManage = 18,

    [Display(Name = "View fill-rate reports")]
    ReportView = 19,

    [Display(Name = "View analytics")]
    AnalyticsView = 20,

    [Display(Name = "View pay cost and margin")]
    MarginView = 21,

    [Display(Name = "View facility value")]
    ValueView = 22,

    [Display(Name = "Manage savings baselines")]
    BaselineManage = 23,

    [Display(Name = "Manage budgets")]
    BudgetManage = 24,

    [Display(Name = "View the audit log")]
    AuditView = 25,

    [Display(Name = "Export compliance records")]
    ComplianceExport = 26,

    [Display(Name = "View business reviews")]
    BusinessReviewView = 27,

    [Display(Name = "Edit message templates")]
    MessageTemplateManage = 28,

    [Display(Name = "Open a clinician's phone preview")]
    PhonePreview = 29,

    [Display(Name = "Manage the escalation plan")]
    EscalationManage = 30,

    [Display(Name = "Manage the float pool")]
    FloatPoolManage = 31,
}

public enum PermissionCategoryConstants
{
    [Display(Name = "Unknown")]
    Unknown = 0,

    [Display(Name = "Accounts")]
    Accounts = 1,

    [Display(Name = "Facilities and clinicians")]
    People = 2,

    [Display(Name = "Rates")]
    Rates = 3,

    [Display(Name = "Shifts")]
    Shifts = 4,

    [Display(Name = "Operations")]
    Operations = 5,
}

public static class PermissionCategoryExtensions
{
    /// <summary>The category a permission is grouped under. A new permission needs a case here.</summary>
    public static PermissionCategoryConstants GetCategoryForPermission(this PermissionConstants permission)
        => permission switch
        {
            PermissionConstants.UserView or PermissionConstants.UserManage => PermissionCategoryConstants.Accounts,
            PermissionConstants.FacilityView or PermissionConstants.FacilityManage
                or PermissionConstants.ClinicianView or PermissionConstants.ClinicianManage => PermissionCategoryConstants.People,
            PermissionConstants.RateCardManage or PermissionConstants.PayRateView
                or PermissionConstants.BillRateView => PermissionCategoryConstants.Rates,
            PermissionConstants.ShiftView or PermissionConstants.ShiftPost or PermissionConstants.ShiftClaim
                or PermissionConstants.RequestReview or PermissionConstants.FavoriteManage
                or PermissionConstants.RatingSubmit => PermissionCategoryConstants.Shifts,
            PermissionConstants.EligibilityExplain or PermissionConstants.NotificationLogView
                or PermissionConstants.NotificationSettingsManage or PermissionConstants.ReportView
                or PermissionConstants.AnalyticsView or PermissionConstants.MarginView
                or PermissionConstants.ValueView or PermissionConstants.BaselineManage or PermissionConstants.BudgetManage
                or PermissionConstants.AuditView or PermissionConstants.ComplianceExport or PermissionConstants.BusinessReviewView or PermissionConstants.MessageTemplateManage or PermissionConstants.PhonePreview or PermissionConstants.EscalationManage or PermissionConstants.FloatPoolManage => PermissionCategoryConstants.Operations,
            _ => PermissionCategoryConstants.Unknown,
        };
}
