using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Nullref.Common.Caching;
using Nullref.Common.DependencyInjection;
using Nullref.Common.ModelBases;
using Nullref.ShiftMarketplace.DataStorage.Services.Core;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.RecurringJobs;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Tests;

/// <summary>
/// The real service graph over a fresh in-memory database, with a pinned clock and a settable caller.
/// Tests seed entities straight into <see cref="Context"/> and call the services as a given account.
/// </summary>
public sealed class ServiceHarness : IDisposable
{
    /// <summary>"Today" for every test: Wednesday 2026-10-14, 12:00 UTC.</summary>
    public static readonly DateTime Now = new(2026, 10, 14, 12, 0, 0, DateTimeKind.Utc);

    private readonly ServiceProvider _root;
    private readonly IServiceScope _scope;

    public ServiceHarness(Action<DbContextOptionsBuilder>? configureDatabase = null)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection().Build();
        var services = new ServiceCollection();
        var databaseName = "sm-" + Guid.NewGuid().ToString("N");

        services.AddLogging();
        services.AddSingleton<Nullref.EFCore.Extensions.IContextStartup>(new Nullref.EFCore.Extensions.ContextStartup(null));
        services.AddDbContext<DataContext>(o =>
        {
            if (configureDatabase is not null)
                configureDatabase(o);
            else
                o.UseInMemoryDatabase(databaseName).ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning));
        });
        services.AddSingleton(new JwtSettings { Issuer = "i", Audience = "a", SigningKey = "test-signing-key-test-signing-key-0123456789" });
        services.AddSingleton(new NotificationSettings());
        services.AddSingleton(new TransportSettings());
        services.AddSingleton(new DemoSettings());
        Clock = new MutableDateService(Now);
        services.AddSingleton<IDateService>(Clock);
        services.AddSingleton<ICacheProvider, MemoryCacheProvider>();
        services.AddScoped<UserContextModel>();
        services.AddScoped<IUserContextService>(sp => sp.GetRequiredService<UserContextModel>());
        services.InstallServicesAllAssemblies(configuration, typeof(ServiceBase).Assembly.ToAssemblies()
            .Include<ServiceBase>()
            .Include<Nullref.ShiftMarketplace.Integrations.CredentialVault.Services.LocalCredentialStatusProvider>()
            .Include<Nullref.ShiftMarketplace.Integrations.Notifications.Services.NotificationService>()
            .Include<Nullref.ShiftMarketplace.Integrations.Documents.Services.SimulatedPdfRenderer>()
            .Include<Nullref.ShiftMarketplace.Integrations.Timesheets.Services.LogOnlyTimesheetsGateway>());

        // The same pipeline as the API, so a test can send a command and see its audit event.
        services.AddMediatR(typeof(ServiceBase).Assembly);
        services.AddScoped(typeof(MediatR.IPipelineBehavior<,>), typeof(Features.Audit.Utilities.AuditBehavior<,>));

        _root = services.BuildServiceProvider();
        _scope = _root.CreateScope();
    }

    /// <summary>The pinned clock; tests move it with <see cref="MutableDateService.Set"/>.</summary>
    public MutableDateService Clock { get; }

    public DataContext Context => Get<DataContext>();

    public T Get<T>() where T : notnull => _scope.ServiceProvider.GetRequiredService<T>();

    /// <summary>Builds a class that is not registered (a recurring job) with its dependencies from the harness.</summary>
    public T Create<T>() where T : notnull => ActivatorUtilities.CreateInstance<T>(_scope.ServiceProvider);

    /// <summary>Makes <paramref name="user"/> the caller of every service from now on.</summary>
    public void SignInAs(AppUser user) => Get<UserContextModel>().UserId = user.Id;

    public void SignOut() => Get<UserContextModel>().UserId = Guid.Empty;

    public void Dispose()
    {
        _scope.Dispose();
        _root.Dispose();
    }
}

public sealed class FixedDateService(DateTime now) : IDateService
{
    public DateTime CurrentDate => now;
    public Func<DateTime> Function { get; } = () => now;
    public DateTime Today => now.Date;
}

public sealed class MutableDateService(DateTime now) : IDateService
{
    private DateTime _now = DateTime.SpecifyKind(now, DateTimeKind.Utc);

    public DateTime CurrentDate => _now;
    public Func<DateTime> Function => () => _now;
    public DateTime Today => _now.Date;

    public void Set(DateTime utc) => _now = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
}
