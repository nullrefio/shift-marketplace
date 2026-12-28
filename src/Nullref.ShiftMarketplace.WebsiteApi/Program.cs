using System.Globalization;
using Serilog;
using Serilog.Events;
using Microsoft.AspNetCore.HttpOverrides;
using Nullref.ShiftMarketplace.Infrastructure.ConfigurationProviders;
using Nullref.ShiftMarketplace.WebsiteApi.Middleware;
using Nullref.ShiftMarketplace.WebsiteApi.Startup;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("en-US");
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("en-US");

Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    // Source order and the Debug-only appsettings.development.json (standards.md section 20).
    builder.Configuration.StandardConfig(args);

    builder.Host.UseSerilog((context, services, configuration) => configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext(), preserveStaticLogger: true);

    var rateLimits = builder.Configuration.GetSection("RateLimit").Get<RateLimitSettings>() ?? new RateLimitSettings();

    builder.Services
        .AddShiftMarketplaceSettings(builder.Configuration)
        .AddShiftMarketplaceData(builder.Configuration)
        .AddShiftMarketplaceServices(builder.Configuration)
        .AddShiftMarketplaceAuthentication()
        .AddShiftMarketplaceRateLimiting(rateLimits)
        .AddShiftMarketplaceSwagger();

    builder.Services.AddShiftMarketplaceControllers();

    // The allow-list is exactly the website origin(s) from configuration (standards.md section 26, ports).
    var corsOrigins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [];
    builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(corsOrigins).AllowAnyHeader().AllowAnyMethod()));
    builder.Services.AddHostedService<RecurringJobHostedService>();

    var app = builder.Build();

    // Behind a reverse proxy the client address is the forwarded one; the rate limiter and the user context read it.
    // The API is reachable only from the proxy on the compose network, so the default loopback-only trust
    // would ignore X-Forwarded-For and put every user in one rate-limit bucket. Trust the network, not a fixed IP.
    var forwarded = new ForwardedHeadersOptions { ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto };
    forwarded.KnownIPNetworks.Clear();
    forwarded.KnownProxies.Clear();
    app.UseForwardedHeaders(forwarded);

    app.UseSerilogRequestLogging(options =>
    {
        // Log the path without its query string (PathRedactor).
        options.GetMessageTemplateProperties = (httpContext, _, elapsedMs, statusCode) =>
        [
            new Serilog.Events.LogEventProperty("RequestMethod", new ScalarValue(httpContext.Request.Method)),
            new Serilog.Events.LogEventProperty("RequestPath", new ScalarValue(PathRedactor.Redact(httpContext.Request.Path.Value))),
            new Serilog.Events.LogEventProperty("StatusCode", new ScalarValue(statusCode)),
            new Serilog.Events.LogEventProperty("Elapsed", new ScalarValue(elapsedMs)),
        ];
    });

    if (app.Environment.IsDevelopment())
        app.UseDeveloperExceptionPage();

    // Registered AFTER the developer page so a mapped exception is not swallowed into a generic 500 page.
    app.ConfigureExceptionHandler();
    app.UseMiddleware<SecurityHeadersMiddleware>();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI(o => { o.RoutePrefix = "api/swagger"; o.SwaggerEndpoint("/swagger/v1/swagger.json", "Nullref Shift Marketplace API v1"); });
    }
    else
    {
        // The contract is still served (the website's client is generated from it) but without the UI.
        app.UseSwagger();
    }

    app.UseRouting();
    app.UseCors();
    app.UseRateLimiter();
    app.UseAuthentication();
    app.UseMiddleware<UserContextMiddleware>();
    app.UseAuthorization();
    app.MapControllers();

    await app.RunAsync();
    return 0;
}
catch (Exception exception) when (exception is not HostAbortedException)
{
    Log.Fatal(exception, "Host terminated unexpectedly");
    return 1;
}
finally
{
    Log.CloseAndFlush();
}

/// <summary>Makes the entry point visible to <c>WebApplicationFactory&lt;Program&gt;</c> in the test projects.</summary>
public partial class Program
{
}
