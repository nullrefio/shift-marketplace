using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Nullref.EFCore.Extensions;
using Nullref.ShiftMarketplace.Infrastructure.ConfigurationProviders;
using Serilog;

namespace Nullref.ShiftMarketplace.DataStorage.Migrations;

/// <summary>
/// The migration runner. Applies every pending migration to the configured database and exits -
/// this is what the deploy pipeline runs before starting the API, and what a developer runs after
/// pulling a new migration. The API itself never migrates (standards.md §6).
/// </summary>
/// <remarks>
/// Configuration follows <c>StandardConfig</c>, so <c>ConnectionStrings__Default</c> from the
/// deploy compose file wins over any local file. There is no hand-written SQL to run after
/// <c>Database.Migrate()</c>. Seeding is not done here either: it belongs to the MockData harness
/// (standards.md section 6).
/// </remarks>
public class Program
{
    public static async Task<int> Main(string[] args)
    {
        Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateLogger();

        try
        {
            var configuration = new ConfigurationBuilder().StandardConfig(args).Build();

            Log.Logger = new LoggerConfiguration()
                .ReadFrom.Configuration(configuration)
                .Enrich.FromLogContext()
                .CreateLogger();

            var connectionString = configuration.GetConnectionString("Default");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                Log.Fatal(
                    "No ConnectionStrings:Default value found. Set it in appsettings.development.json " +
                    "or as the ConnectionStrings__Default environment variable.");
                return 1;
            }

            var options = new DbContextOptionsBuilder<DataMigrationContext>()
                .UseShiftMarketplaceNpgsql(connectionString)
                .Options;

            using (var context = new DataMigrationContext(new ContextStartup(null), options))
            {
                Log.Information("Applying migrations (history table {HistoryTable})...", DataMigrationContext.HistoryTable);
                await context.Database.MigrateAsync();
                Log.Information("Migrations applied");
            }

            return 0;
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Migration runner failed");
            return 1;
        }
        finally
        {
            await Log.CloseAndFlushAsync();
        }
    }
}
