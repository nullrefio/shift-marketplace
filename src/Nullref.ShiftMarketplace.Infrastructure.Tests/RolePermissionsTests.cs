namespace Nullref.ShiftMarketplace.Infrastructure.Tests;

public class RolePermissionsTests
{
    [Fact]
    public void Clinician_NeverSeesBillRates()
        => Assert.False(RolePermissions.Has(UserRoleConstants.Clinician, PermissionConstants.BillRateView));

    [Theory]
    [InlineData(UserRoleConstants.FacilityManager)]
    [InlineData(UserRoleConstants.FacilityScheduler)]
    public void FacilityUser_NeverSeesPayRates(UserRoleConstants role)
        => Assert.False(RolePermissions.Has(role, PermissionConstants.PayRateView));

    [Fact]
    public void Admin_HoldsEveryPermission_ExceptTheClinicianOnlyOne()
    {
        var expected = Enum.GetValues<PermissionConstants>().Where(x => x != PermissionConstants.Unknown && x != PermissionConstants.ShiftClaim);
        Assert.Equivalent(expected, RolePermissions.For(UserRoleConstants.Admin), strict: false);
        Assert.False(RolePermissions.Has(UserRoleConstants.Admin, PermissionConstants.ShiftClaim));
    }

    [Fact]
    public void OnlyClinicians_CanClaimShifts()
    {
        foreach (var role in Enum.GetValues<UserRoleConstants>().Where(x => x != UserRoleConstants.Unknown))
            Assert.Equal(role == UserRoleConstants.Clinician, RolePermissions.Has(role, PermissionConstants.ShiftClaim));
    }

    [Fact]
    public void OnlyAgencyStaff_CanExplainEligibility()
    {
        foreach (var role in Enum.GetValues<UserRoleConstants>().Where(x => x != UserRoleConstants.Unknown))
        {
            var has = RolePermissions.Has(role, PermissionConstants.EligibilityExplain);
            Assert.Equal(RolePermissions.IsStaff(role), has);
        }
    }
}
