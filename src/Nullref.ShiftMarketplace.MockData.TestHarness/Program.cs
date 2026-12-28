using System.Diagnostics;
using Microsoft.Extensions.Configuration;
using Nullref.ShiftMarketplace.Infrastructure.ConfigurationProviders;

namespace Nullref.ShiftMarketplace.MockData.TestHarness;

/// <summary>
/// Fills a database with mock data and prints what it made.
/// <code>
/// dotnet run --project Nullref.ShiftMarketplace.MockData.TestHarness -- --connection "Host=localhost;Database=shifts;Username=postgres;Password=<local password>"
/// dotnet run --project Nullref.ShiftMarketplace.MockData.TestHarness -- --in-memory          # smoke run, nothing is kept
/// </code>
/// Without <c>--connection</c> the connection string comes from <c>StandardConfig</c> (appsettings.development.json, then ConnectionStrings__Default).
/// The database must already be migrated (<c>dotnet run --project Nullref.ShiftMarketplace.DataStorage.Migrations</c>). Every run first clears all data, then creates fresh mock data.
/// </summary>
public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        var inMemory = args.Contains("--in-memory");
        var connection = Option(args, "--connection") ?? new ConfigurationBuilder().StandardConfig(args).Build().GetConnectionString("Default");
        var seed = int.TryParse(Option(args, "--seed"), out var s) ? s : new MockDataOptions().Seed;

        if (args.Contains("--help") || (!inMemory && string.IsNullOrWhiteSpace(connection)))
        {
            Console.WriteLine("Usage: --connection <npgsql connection string> | --in-memory   [--seed <n>]");
            Console.WriteLine("       (or set ConnectionStrings__Default). The database must be migrated; it is cleared on every run.");
            return args.Contains("--help") ? 0 : 2;
        }

        // The data is disposable, so skip the disk flush on every commit: the simulation makes thousands of small commits.
        if (!inMemory && !connection!.Contains("synchronous_commit", StringComparison.OrdinalIgnoreCase))
            connection = connection.TrimEnd(';') + ";Options=-c synchronous_commit=off";

        // Disposable data, so let a constraint failure name the offending key instead of "Detail redacted".
        if (!inMemory && !connection!.Contains("Include Error Detail", StringComparison.OrdinalIgnoreCase))
            connection += ";Include Error Detail=true";

        var name = "harness-";
        using var provider = MockDataHost.Build(inMemory
            ? o => o.UseInMemoryDatabase(name).ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            : o => o.UseShiftMarketplaceNpgsql(connection!));

        var clock = Stopwatch.StartNew();
        try
        {
            var summary = await new MockDataGenerator(provider).Generate(new MockDataOptions { Seed = seed });
            Console.WriteLine(summary);
            Console.WriteLine($"Done in {clock.Elapsed.TotalSeconds:N1}s ({(inMemory ? "in-memory, discarded" : "saved")}).");
            return 0;
        }
        catch (InvalidOperationException ex) when (ex.Message.StartsWith("The database already has data", StringComparison.Ordinal))
        {
            Console.Error.WriteLine(ex.Message);
            return 3;
        }
    }

    private static string? Option(string[] args, string name)
    {
        var i = Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }
}
