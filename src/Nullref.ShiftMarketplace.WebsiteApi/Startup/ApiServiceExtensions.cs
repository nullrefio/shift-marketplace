using System.Reflection;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Nullref.Common.Caching;
using Nullref.Common.DependencyInjection;
using Nullref.Common.SwaggerConfiguration;
using Nullref.EFCore.Extensions;
using Nullref.ShiftMarketplace.DataStorage;
using Nullref.ShiftMarketplace.DataStorage.Services.Core;
using Nullref.ShiftMarketplace.WebsiteApi.Binding;
using NodaTime;
using NodaTime.Serialization.SystemTextJson;

namespace Nullref.ShiftMarketplace.WebsiteApi.Startup;

/// <summary>
/// Everything the host registers, grouped by concern. Business services are not listed here: they carry
/// <c>[ScopedLifetime]</c> and <c>InstallServicesAllAssemblies</c> finds them (standards.md §13).
/// </summary>
public static class ApiServiceExtensions
{
    public static IServiceCollection AddShiftMarketplaceSettings(this IServiceCollection services, IConfiguration configuration)
    {
        var jwt = configuration.GetSection("Jwt").Get<JwtSettings>() ?? new JwtSettings();

        // Fail at boot rather than sign with an empty key; an empty audience makes every call after login a 401 (see JwtSettings).
        if (string.IsNullOrWhiteSpace(jwt.SigningKey) || jwt.SigningKey.Length < 32)
            throw new InvalidOperationException("Jwt:SigningKey is not configured (at least 32 characters). Set Jwt__SigningKey, or copy appsettings.development.example.json to appsettings.development.json.");
        if (string.IsNullOrWhiteSpace(jwt.Issuer) || string.IsNullOrWhiteSpace(jwt.Audience))
            throw new InvalidOperationException("Jwt:Issuer and Jwt:Audience must both be configured.");

        services.AddSingleton(jwt);
        // Both notification kill switches default to off (decision D10): nothing is sent until a channel is turned on.
        services.AddSingleton(configuration.GetSection(NotificationSettings.SectionName).Get<NotificationSettings>() ?? new NotificationSettings());
        services.AddSingleton(configuration.GetSection(DemoSettings.SectionName).Get<DemoSettings>() ?? new DemoSettings());
        services.AddSingleton(configuration.GetSection(SmsSettings.SectionName).Get<SmsSettings>() ?? new SmsSettings());
        services.AddSingleton(configuration.GetSection(TransportSettings.SectionName).Get<TransportSettings>() ?? new TransportSettings());
        services.AddSingleton(configuration.GetSection("RateLimit").Get<RateLimitSettings>() ?? new RateLimitSettings());
        services.AddSingleton(configuration.GetSection("RecurringJobs").Get<RecurringJobSettings>() ?? new RecurringJobSettings());
        return services;
    }

    public static IServiceCollection AddShiftMarketplaceData(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("ConnectionStrings:Default is not configured. Set ConnectionStrings__Default, or copy appsettings.development.example.json to appsettings.development.json.");

        services.AddSingleton<IContextStartup>(new ContextStartup(null));
        services.AddDbContext<DataContext>(options => options.UseShiftMarketplaceNpgsql(connectionString));
        return services;
    }

    /// <summary>Attribute-registered services, MediatR handlers, the user context and the clock and cache.</summary>
    public static IServiceCollection AddShiftMarketplaceServices(this IServiceCollection services, IConfiguration configuration)
    {
        var assemblies = typeof(ServiceBase).Assembly.ToAssemblies()
            .Include<ServiceBase>()
            .Include<Nullref.ShiftMarketplace.Integrations.CredentialVault.Services.LocalCredentialStatusProvider>()
            .Include<Nullref.ShiftMarketplace.Integrations.Notifications.Services.NotificationService>()
            .Include<Nullref.ShiftMarketplace.Integrations.Documents.Services.SimulatedPdfRenderer>()
            .Include<Nullref.ShiftMarketplace.Integrations.Timesheets.Services.LogOnlyTimesheetsGateway>()
            .Include<Program>();

        services.InstallServicesAllAssemblies(configuration, assemblies);
        services.AddMediatR(typeof(ServiceBase).Assembly);
        // Every command writes an audit_event after it succeeds (step 27). Registered after AddMediatR so it wraps the handlers.
        services.AddScoped(typeof(MediatR.IPipelineBehavior<,>), typeof(Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Audit.Utilities.AuditBehavior<,>));

        // ONE instance serves both the middleware that writes the caller and the services that read it.
        services.AddScoped<UserContextModel>();
        services.AddScoped<IUserContextService>(sp => sp.GetRequiredService<UserContextModel>());

        services.AddHttpContextAccessor();
        services.TryAddSingletonIfMissing<IDateService>(() => new DateService());
        services.TryAddSingletonIfMissing<ICacheProvider>(() => new MemoryCacheProvider());
        return services;
    }

    public static IServiceCollection AddShiftMarketplaceAuthentication(this IServiceCollection services)
    {
        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();

        // Bound from the settings singleton so tests and deployments change the key in one place.
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<JwtSettings>((options, jwt) =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(1),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                };
            });

        services.AddAuthorization();
        return services;
    }

    public static IServiceCollection AddShiftMarketplaceRateLimiting(this IServiceCollection services, RateLimitSettings settings)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                RateLimitPartition.GetFixedWindowLimiter(Client(context), _ => Window(settings.GlobalPerMinute)));

            options.AddPolicy(RateLimitSettings.LoginPolicy, context =>
                RateLimitPartition.GetFixedWindowLimiter("login:" + Client(context), _ => Window(settings.LoginPerMinute)));

            options.AddPolicy(RateLimitSettings.SmsInboundPolicy, context =>
                RateLimitPartition.GetFixedWindowLimiter("sms:" + Client(context), _ => Window(settings.SmsInboundPerMinute)));
        });
        return services;
    }

    public static IMvcBuilder AddShiftMarketplaceControllers(this IServiceCollection services)
    {
        return services
            .AddControllers()
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
                options.JsonSerializerOptions.ConfigureForNodaTime(DateTimeZoneProviders.Tzdb);
            })
            .AddMvcOptions(options => options.ModelBinderProviders.Insert(0, new NodaTimeModelBinderProvider()))
            .AddApplicationPart(typeof(Program).Assembly);
    }

    public static IServiceCollection AddShiftMarketplaceSwagger(this IServiceCollection services)
    {
        services.AddApiVersioning(options =>
        {
            options.DefaultApiVersion = new Microsoft.AspNetCore.Mvc.ApiVersion(1, 0);
            options.AssumeDefaultVersionWhenUnspecified = true;
            options.ReportApiVersions = false;
        });
        services.AddVersionedApiExplorer(options =>
        {
            options.GroupNameFormat = "'v'VVV";
            options.SubstituteApiVersionInUrl = true;
        });

        services.Configure(
            new SwaggerInfo
            {
                Title = "Nullref Shift Marketplace API",
                ApiVersion = "v1",
                Description = "Per diem shift marketplace: facilities post single shifts, eligible clinicians claim them. Proof of concept.",
                Company = "Nullref",
                CompanyUrl = "https://nullref.io",
                Email = "cdavis@nullref.io",
                ContactUrl = "https://nullref.io",
                TermsUrl = "https://nullref.io",
                AppVersion = "1.0.0",
                AllowAuthorization = true,
                EnableAnnotationsForInheritance = true,
                EnableAnnotationsForPolymorphism = true,
                ForceDateTimeOffsetToUtc = true,
            },
            _ =>
            {
                // NodaTime schemas are already configured by SwaggerSetup.Configure; configuring them again throws on a duplicate key.
            });

        return services;
    }

    private static string Client(HttpContext context) => context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    private static FixedWindowRateLimiterOptions Window(int perMinute) => new()
    {
        PermitLimit = Math.Max(1, perMinute),
        Window = TimeSpan.FromMinutes(1),
        QueueLimit = 0,
        AutoReplenishment = true,
    };

    private static void TryAddSingletonIfMissing<T>(this IServiceCollection services, Func<T> create)
        where T : class
    {
        if (!services.Any(x => x.ServiceType == typeof(T)))
            services.AddSingleton(create());
    }
}
