using Microsoft.Extensions.Logging;
using Nullref.Common.ModelBases.Exceptions;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core;

public interface IServiceConfiguration
{
    DataContext Context { get; }
    ILoggerFactory LoggerFactory { get; }
    IUserContextService UserContextService { get; }
    ICacheProvider LocalCache { get; }
    IDateService DateService { get; }
}

[ScopedLifetime]
public class ServiceConfiguration : IServiceConfiguration
{
    public ServiceConfiguration(
        DataContext context,
        ILoggerFactory loggerFactory,
        IUserContextService userContextService,
        ICacheProvider localCache,
        IDateService dateService)
    {
        Context = context;
        LoggerFactory = loggerFactory;
        UserContextService = userContextService;
        LocalCache = localCache;
        DateService = dateService;
    }

    public DataContext Context { get; }
    public ILoggerFactory LoggerFactory { get; }
    public IUserContextService UserContextService { get; }
    public ICacheProvider LocalCache { get; }
    public IDateService DateService { get; }
}

/// <summary>
/// The base every feature service derives from.
/// </summary>
/// <remarks>
/// The calling account is <c>_userContextService.UserId</c>, an <c>AppUser.Id</c>. The API's
/// <c>UserContextMiddleware</c> puts it there once per request from the validated bearer token, which
/// is why a service can trust it without the controller passing anything. Never take the caller as a
/// method argument (standards.md): a caller id that travels as a parameter is a caller id a future
/// call site can get wrong. An anonymous request leaves it at <see cref="Guid.Empty"/>, which matches
/// no account row.
/// </remarks>
public abstract class ServiceBase : DatabaseService
{
    protected readonly IServiceConfiguration _serviceConfiguration;
    protected ICacheProvider _localCache => _serviceConfiguration.LocalCache;

    /// <summary>The clock. Services read the time from here, never from <c>DateTime.UtcNow</c>, so a test can pin it.</summary>
    protected IDateService _dateService => _serviceConfiguration.DateService;

    protected ServiceBase(IServiceConfiguration serviceConfiguration)
        : base(serviceConfiguration.Context, serviceConfiguration.LoggerFactory, serviceConfiguration.UserContextService)
    {
        _serviceConfiguration = serviceConfiguration.ThrowIfArgumentNull();
    }
}

public abstract class DatabaseService : LoggerContainer
{
    protected readonly IUserContextService _userContextService;
    protected readonly DataContext _context;
    private readonly DisposableCollector _collector = new();

    protected DatabaseService(DataContext context, ILoggerFactory loggerFactory, IUserContextService userContextService)
        : base(loggerFactory)
    {
        _context = context.ThrowIfArgumentNull();
        _userContextService = userContextService.ThrowIfArgumentNull();
        _collector.Add(_logger.WithScope(new
        {
            userContextService.ScopeId,
            userContextService.TrackingId,
        }));
    }

    public IUserContextService UserContextService => _userContextService;

    /// <summary>
    /// The calling account, required to exist and be active. Read from the database on every call
    /// rather than carried in the bearer token, so disabling an account or changing its role takes
    /// effect on the next request instead of when the token expires.
    /// </summary>
    protected async Task<DbEntity.AppUser> GetCaller()
    {
        var user = await _context.AppUser
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == _userContextService.UserId);

        if (user is null || !user.IsActive)
            throw new UnauthorizedException();

        return user;
    }

    /// <summary>The calling account, refused with a 403 unless its role holds <paramref name="permission"/>.</summary>
    protected async Task<DbEntity.AppUser> RequirePermission(PermissionConstants permission)
    {
        var user = await GetCaller();

        if (!RolePermissions.Has(user.Role, permission))
            throw new ForbiddenException();

        return user;
    }

    /// <summary>The <c>Clinician.Id</c> linked to the caller's account, or null when the caller is not a clinician.</summary>
    protected async Task<Guid?> GetCallerClinicianId()
    {
        return await _context.Clinician
            .AsNoTracking()
            .Where(x => x.AppUserId == _userContextService.UserId && x.IsActive)
            .Select(x => (Guid?)x.Id)
            .FirstOrDefaultAsync();
    }

    /// <summary>The facility a facility-role caller works for (active link), or null for anyone else.</summary>
    protected async Task<Guid?> GetCallerFacilityId()
    {
        return await _context.FacilityUser
            .AsNoTracking()
            .Where(x => x.AppUserId == _userContextService.UserId)
            .Select(x => (Guid?)x.FacilityId)
            .FirstOrDefaultAsync();
    }

    /// <summary>
    /// The facilities the caller may see (no tracking): agency staff with <c>FacilityView</c> see all, a facility
    /// user sees only their own facility. A clinician is a 403 (they see facilities only through a shift they are
    /// eligible for). Every feature that hangs off a facility starts here, so the scope rule lives in one place.
    /// </summary>
    protected async Task<IQueryable<DbEntity.Facility>> VisibleFacilities()
    {
        var caller = await RequirePermission(PermissionConstants.FacilityView);
        var query = _context.Facility.AsNoTracking();

        if (RolePermissions.IsStaff(caller.Role))
            return query;

        var facilityId = await GetCallerFacilityId();
        return query.Where(x => x.Id == facilityId);
    }

    /// <summary>
    /// The shifts the caller may see by scope alone (no tracking): agency staff with <c>ShiftView</c> see all, a
    /// facility user sees their facility's. A clinician is a 403 here: a clinician's shifts are the ones the
    /// eligibility engine offers them, so that query goes through <c>EligibilityService</c>, never through this one.
    /// </summary>
    protected async Task<IQueryable<DbEntity.Shift>> VisibleShifts()
    {
        var caller = await RequirePermission(PermissionConstants.ShiftView);
        var query = _context.Shift.AsNoTracking();

        if (RolePermissions.IsStaff(caller.Role))
            return query;

        var facilityId = await GetCallerFacilityId();
        return query.Where(x => x.FacilityId == facilityId);
    }

    /// <summary>One facility the caller may see (no tracking), or a 404 so the endpoint does not confirm which facilities exist.</summary>
    protected async Task<DbEntity.Facility> GetVisibleFacility(Guid facilityId)
    {
        var query = await VisibleFacilities();
        return await query.FirstOrDefaultAsync(x => x.Id == facilityId).ThrowIfNotFoundAsync(nameof(_context.Facility));
    }

    /// <summary>One shift the caller may see by scope (no tracking), or a 404.</summary>
    protected async Task<DbEntity.Shift> GetVisibleShift(Guid shiftId)
    {
        var query = await VisibleShifts();
        return await query.FirstOrDefaultAsync(x => x.Id == shiftId).ThrowIfNotFoundAsync(nameof(_context.Shift));
    }

    /// <summary>
    /// The calling account, allowed to read (<c>ClinicianView</c>) or change (<c>ClinicianManage</c>) the clinician's profile, or to
    /// act on their own record when the caller is that clinician. Anyone else is a 403.
    /// </summary>
    protected async Task<DbEntity.AppUser> RequireClinicianAccess(Guid clinicianId, bool write)
    {
        var caller = await GetCaller();
        if (RolePermissions.Has(caller.Role, write ? PermissionConstants.ClinicianManage : PermissionConstants.ClinicianView))
            return caller;

        if (caller.Role == UserRoleConstants.Clinician && await GetCallerClinicianId() == clinicianId)
            return caller;

        throw new ForbiddenException();
    }

    protected override void Dispose(bool disposing)
    {
        (_collector as IDisposable).Dispose();
        base.Dispose(disposing);
    }
}

/// <remarks>
/// Deliberately <b>not</b> <c>[ScopedLifetime]</c>. The API registers it by hand, once, and forwards
/// <c>IUserContextService</c> to that same instance (standards.md). An attribute here would make
/// <c>InstallServicesAllAssemblies</c> register it a second time, so the middleware would write the
/// caller onto one object and every service would read an empty id off another.
/// </remarks>
public class UserContextModel : BaseUserContextService
{
    public override bool HasUserValue => UserId != Guid.Empty;
}
