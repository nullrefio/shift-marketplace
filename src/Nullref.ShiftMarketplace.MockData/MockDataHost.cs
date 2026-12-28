using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Nullref.Common.Caching;
using Nullref.Common.DependencyInjection;
using Nullref.Common.ModelBases;
using Nullref.EFCore.Extensions;
using Nullref.ShiftMarketplace.DataStorage.Services.Core;

namespace Nullref.ShiftMarketplace.MockData;

/// <summary>
/// The real service graph (the same attribute-installed services the API runs) over a database the caller chooses.
/// The generator drives it exactly as a client would: sign in as a person, call a service, switch person.
/// </summary>
public static class MockDataHost
{
    /// <param name="configureDatabase">PostgreSQL for a real database, InMemory for a smoke run or a test.</param>
    /// <param name="fixedNowUtc">Pins the clock (tests). Null uses the real clock.</param>
    public static ServiceProvider Build(Action<DbContextOptionsBuilder> configureDatabase, DateTime? fixedNowUtc = null, Action<ILoggingBuilder>? logging = null)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection().Build();
        var services = new ServiceCollection();

        services.AddLogging(b => (logging ?? (x => x.SetMinimumLevel(LogLevel.Warning)))(b));
        services.AddSingleton<IContextStartup>(new ContextStartup(null));
        services.AddDbContext<DataContext>(configureDatabase);
        services.AddSingleton(new JwtSettings { Issuer = "mock", Audience = "mock", SigningKey = "mock-signing-key-mock-signing-key-0123456789" });
        services.AddSingleton(new NotificationSettings { EmailEnabled = true, PushEnabled = true, SmsEnabled = true, MaxOffersPerClinicianPerDay = 50, PublicBaseUrl = Environment.GetEnvironmentVariable("Notifications__PublicBaseUrl") ?? new NotificationSettings().PublicBaseUrl });
        services.AddSingleton(new TransportSettings());
        services.AddSingleton(new DemoSettings());
        // The generator moves this clock forward day by day to simulate four weeks of marketplace activity.
        var clock = new MutableDateService(fixedNowUtc ?? DateTime.UtcNow);
        services.AddSingleton(clock);
        services.AddSingleton<IDateService>(clock);
        services.AddSingleton<ICacheProvider, MemoryCacheProvider>();
        services.AddScoped<UserContextModel>();
        services.AddScoped<IUserContextService>(sp => sp.GetRequiredService<UserContextModel>());
        services.InstallServicesAllAssemblies(configuration, typeof(ServiceBase).Assembly.ToAssemblies()
            .Include<ServiceBase>()
            .Include<Nullref.ShiftMarketplace.Integrations.CredentialVault.Services.LocalCredentialStatusProvider>()
            .Include<Nullref.ShiftMarketplace.Integrations.Notifications.Services.NotificationService>()
            .Include<Nullref.ShiftMarketplace.Integrations.Documents.Services.SimulatedPdfRenderer>()
            .Include<Nullref.ShiftMarketplace.Integrations.Timesheets.Services.LogOnlyTimesheetsGateway>());

        return services.BuildServiceProvider();
    }
}

public sealed class MutableDateService(DateTime now) : IDateService
{
    private DateTime _now = DateTime.SpecifyKind(now, DateTimeKind.Utc);

    public DateTime CurrentDate => _now;
    public Func<DateTime> Function => () => _now;
    public DateTime Today => _now.Date;

    public void Set(DateTime utc) => _now = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
}
