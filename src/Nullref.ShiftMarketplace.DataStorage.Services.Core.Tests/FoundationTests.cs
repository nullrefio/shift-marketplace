using Nullref.Common.ModelBases.Exceptions;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Auth.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Auth.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.User.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.User.Services;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Tests;

/// <summary>Step 4: sign-in, role permissions and the facility scope of a facility-role account.</summary>
public class FoundationTests : IDisposable
{
    private const string Password = "Correct-horse-1";
    private readonly ServiceHarness _h = new();

    public void Dispose() => _h.Dispose();

    private async Task<AppUser> Account(UserRoleConstants role, bool active = true)
    {
        var user = new AppUser
        {
            Email = $"{role.ToString().ToLowerInvariant()}-{Guid.NewGuid():N}@example.com",
            DisplayName = role.ToString(),
            Role = role,
            IsActive = active,
            PasswordHash = PasswordHasher.Hash(Password),
        };
        _h.Context.AppUser.Add(user);
        await _h.Context.SaveChangesAsync();
        return user;
    }

    private async Task<Facility> NewFacility(string name = "General Hospital")
    {
        var facility = new Facility { Name = name, TimeZoneId = "America/Chicago" };
        _h.Context.Facility.Add(facility);
        await _h.Context.SaveChangesAsync();
        return facility;
    }

    [Fact]
    public async Task Login_WithTheRightPassword_ReturnsATokenForTheRole()
    {
        var user = await Account(UserRoleConstants.Scheduler);

        var result = await _h.Get<IAuthService>().Login(new LoginModel { Email = user.Email, Password = Password });

        Assert.False(string.IsNullOrEmpty(result.AccessToken));
        Assert.Equal("Scheduler", result.Role);
    }

    [Fact]
    public async Task Login_WrongPassword_UnknownEmail_AndDisabledAccount_AllUnauthorized()
    {
        var user = await Account(UserRoleConstants.Viewer);
        var disabled = await Account(UserRoleConstants.Viewer, active: false);
        var auth = _h.Get<IAuthService>();

        await Assert.ThrowsAsync<UnauthorizedException>(() => auth.Login(new LoginModel { Email = user.Email, Password = "Wrong-password-9" }));
        await Assert.ThrowsAsync<UnauthorizedException>(() => auth.Login(new LoginModel { Email = "nobody@example.com", Password = Password }));
        await Assert.ThrowsAsync<UnauthorizedException>(() => auth.Login(new LoginModel { Email = disabled.Email, Password = Password }));
    }

    [Fact]
    public async Task GetCurrent_ForAFacilityUser_CarriesItsFacilityAndNoPayRateView()
    {
        var facility = await NewFacility();
        var user = await Account(UserRoleConstants.FacilityManager);
        _h.Context.FacilityUser.Add(new FacilityUser { AppUserId = user.Id, FacilityId = facility.Id });
        await _h.Context.SaveChangesAsync();
        _h.SignInAs(user);

        var me = await _h.Get<IAuthService>().GetCurrent();

        Assert.Equal(facility.Id, me.FacilityId);
        Assert.DoesNotContain(PermissionConstants.PayRateView, me.Permissions);
        Assert.Contains(PermissionConstants.BillRateView, me.Permissions);
    }

    [Fact]
    public async Task CreateUser_FacilityRole_CreatesTheFacilityLink_InOneSave()
    {
        var facility = await NewFacility();
        var admin = await Account(UserRoleConstants.Admin);
        _h.SignInAs(admin);

        var created = await _h.Get<IUserService>().Create(new CreateUserModel
        {
            Email = "manager@example.com",
            DisplayName = "Fran Manager",
            Role = UserRoleConstants.FacilityManager,
            Password = Password,
            FacilityId = facility.Id,
        });

        Assert.Equal(facility.Id, created.FacilityId);
        Assert.Equal(1, await _h.Context.FacilityUser.CountAsync(x => x.FacilityId == facility.Id));
    }

    [Fact]
    public async Task CreateUser_FacilityRoleWithoutAFacility_IsRejected()
    {
        var admin = await Account(UserRoleConstants.Admin);
        _h.SignInAs(admin);

        await Assert.ThrowsAnyAsync<Exception>(() => _h.Get<IUserService>().Create(new CreateUserModel
        {
            Email = "nofacility@example.com",
            DisplayName = "No Facility",
            Role = UserRoleConstants.FacilityScheduler,
            Password = Password,
        }));
    }

    [Fact]
    public async Task CreateUser_AsAScheduler_IsForbidden()
    {
        var scheduler = await Account(UserRoleConstants.Scheduler);
        _h.SignInAs(scheduler);

        await Assert.ThrowsAsync<ForbiddenException>(() => _h.Get<IUserService>().Create(new CreateUserModel
        {
            Email = "x@example.com",
            DisplayName = "X",
            Role = UserRoleConstants.Viewer,
            Password = Password,
        }));
    }

    [Fact]
    public async Task Admin_CannotDisableTheirOwnAccount()
    {
        var admin = await Account(UserRoleConstants.Admin);
        _h.SignInAs(admin);

        await Assert.ThrowsAsync<RequestValidationException>(() => _h.Get<IUserService>().Update(admin.Id, new UpdateUserModel
        {
            DisplayName = admin.DisplayName,
            Role = UserRoleConstants.Admin,
            IsActive = false,
        }));
    }

    [Fact]
    public async Task SignedOut_IsUnauthorized()
    {
        _h.SignOut();

        await Assert.ThrowsAsync<UnauthorizedException>(() => _h.Get<IAuthService>().GetCurrent());
    }
}
