using Nullref.ShiftMarketplace.Domain.Types;

namespace Nullref.ShiftMarketplace.Infrastructure;

/// <summary>
/// Which <see cref="PermissionConstants"/> each <see cref="UserRoleConstants"/> holds. Roles and
/// permissions are resolved here from the role on the <c>app_user</c> row, not carried in the
/// bearer token (standards.md section 21), so changing this table takes effect on the next request.
/// </summary>
/// <remarks>
/// Rate visibility is deliberately split: a clinician never holds <see cref="PermissionConstants.BillRateView"/>
/// and a facility user never holds <see cref="PermissionConstants.PayRateView"/>. The service layer
/// also enforces facility and ownership scope on top of these (a permission says what kind of
/// thing, the service says which one): facility users see only their facility, clinicians only the
/// shifts they are eligible for and their own bookings.
/// </remarks>
public static class RolePermissions
{
    /// <summary>
    /// Everything an agency admin holds. <see cref="PermissionConstants.ShiftClaim"/> is left out on purpose: it is the
    /// clinician's own "work shifts as myself" permission and every endpoint behind it needs a linked <c>Clinician</c> row,
    /// so granting it to an account that is not a clinician only produces a 403 (and sends the admin to the clinician home screen).
    /// </summary>
    private static readonly PermissionConstants[] s_all = Enum.GetValues<PermissionConstants>()
        .Where(x => x is not PermissionConstants.Unknown and not PermissionConstants.ShiftClaim)
        .ToArray();

    private static readonly PermissionConstants[] s_agencyScheduling =
    [
        PermissionConstants.FacilityView, PermissionConstants.ClinicianView,
        PermissionConstants.PayRateView, PermissionConstants.BillRateView,
        PermissionConstants.ShiftView, PermissionConstants.ShiftPost, PermissionConstants.RequestReview,
        PermissionConstants.FavoriteManage, PermissionConstants.EligibilityExplain,
        PermissionConstants.NotificationLogView, PermissionConstants.ReportView, PermissionConstants.AnalyticsView,
        PermissionConstants.PhonePreview,
    ];

    private static readonly IReadOnlyDictionary<UserRoleConstants, PermissionConstants[]> s_byRole =
        new Dictionary<UserRoleConstants, PermissionConstants[]>
        {
            [UserRoleConstants.Admin] = s_all,
            [UserRoleConstants.Scheduler] = s_agencyScheduling,
            [UserRoleConstants.AccountManager] =
            [
                .. s_agencyScheduling,
                PermissionConstants.FacilityManage, PermissionConstants.ClinicianManage, PermissionConstants.RateCardManage,
                PermissionConstants.MarginView, PermissionConstants.ValueView, PermissionConstants.BaselineManage, PermissionConstants.BudgetManage,
                PermissionConstants.AuditView, PermissionConstants.ComplianceExport, PermissionConstants.BusinessReviewView,
            ],
            [UserRoleConstants.Viewer] =
            [
                PermissionConstants.FacilityView, PermissionConstants.ClinicianView,
                PermissionConstants.PayRateView, PermissionConstants.BillRateView,
                PermissionConstants.ShiftView, PermissionConstants.EligibilityExplain,
                PermissionConstants.NotificationLogView, PermissionConstants.ReportView, PermissionConstants.AnalyticsView,
                PermissionConstants.BusinessReviewView,
            ],
            [UserRoleConstants.FacilityManager] =
            [
                PermissionConstants.FacilityView, PermissionConstants.BillRateView,
                PermissionConstants.ShiftView, PermissionConstants.ShiftPost, PermissionConstants.RequestReview,
                PermissionConstants.FavoriteManage, PermissionConstants.RatingSubmit, PermissionConstants.AnalyticsView,
                PermissionConstants.ValueView, PermissionConstants.BudgetManage,
                PermissionConstants.ComplianceExport, PermissionConstants.BusinessReviewView, PermissionConstants.EscalationManage, PermissionConstants.FloatPoolManage,
            ],
            [UserRoleConstants.FacilityScheduler] =
            [
                PermissionConstants.FacilityView, PermissionConstants.BillRateView,
                PermissionConstants.ShiftView, PermissionConstants.ShiftPost, PermissionConstants.RequestReview,
                PermissionConstants.RatingSubmit, PermissionConstants.AnalyticsView, PermissionConstants.ValueView,
                PermissionConstants.BusinessReviewView,
            ],
            [UserRoleConstants.Clinician] =
            [
                PermissionConstants.ShiftClaim, PermissionConstants.PayRateView, PermissionConstants.RatingSubmit,
            ],
        };

    public static IReadOnlyCollection<PermissionConstants> For(UserRoleConstants role)
        => s_byRole.TryGetValue(role, out var permissions) ? permissions : [];

    public static bool Has(UserRoleConstants role, PermissionConstants permission)
        => For(role).Contains(permission);

    /// <summary>Agency staff (everything except clinicians and facility users).</summary>
    public static bool IsStaff(UserRoleConstants role)
        => role is UserRoleConstants.Admin or UserRoleConstants.Scheduler or UserRoleConstants.AccountManager
            or UserRoleConstants.Viewer;

    /// <summary>A facility user: scoped to exactly one facility by <c>facility_user</c>.</summary>
    public static bool IsFacilityUser(UserRoleConstants role)
        => role is UserRoleConstants.FacilityManager or UserRoleConstants.FacilityScheduler;
}
