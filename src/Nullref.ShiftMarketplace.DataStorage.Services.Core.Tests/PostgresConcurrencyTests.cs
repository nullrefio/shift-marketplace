using Nullref.Common.ModelBases.Exceptions;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Services;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Tests;

/// <summary>Runs only when <c>SM_TEST_POSTGRES</c> holds a connection string to a scratch PostgreSQL database (it is dropped and recreated).</summary>
public sealed class PostgresFactAttribute : FactAttribute
{
    public const string Variable = "SM_TEST_POSTGRES";

    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(Variable)))
            Skip = $"Set {Variable} to a scratch PostgreSQL connection string to run this test.";
    }
}

/// <summary>
/// The double-booking proof (decision D6) the in-memory provider cannot give: two simultaneous claims of one shift produce
/// exactly one booking, and the loser gets "just taken" (409). It needs PostgreSQL because the guard is the advisory lock plus the
/// filtered unique index on <c>booking.shift_id</c>. The schema comes from <c>EnsureCreated</c> (the model, including that index), so
/// the test does not depend on the migration.
/// </summary>
public class PostgresConcurrencyTests
{
    private static Action<DbContextOptionsBuilder> Postgres(string connection) => o => o.UseShiftMarketplaceNpgsql(connection);

    /// <summary>
    /// Drops and creates the scratch database with plain SQL. <c>EnsureDeleted</c>/<c>EnsureCreated</c> cannot be used for this: the model's
    /// default collation (<c>ci_collation</c>) is an ICU collation defined inside the database, and EF would pass it to
    /// <c>CREATE DATABASE</c> as <c>LC_COLLATE</c>, which PostgreSQL rejects. The real runner connects to a database that already exists.
    /// </summary>
    private static async Task RecreateDatabase(string connection)
    {
        var builder = new Npgsql.NpgsqlConnectionStringBuilder(connection);
        var name = builder.Database ?? throw new InvalidOperationException($"{PostgresFactAttribute.Variable} must name a database.");
        builder.Database = "postgres";
        builder.Pooling = false;

        await using var admin = new Npgsql.NpgsqlConnection(builder.ConnectionString);
        await admin.OpenAsync();
        foreach (var sql in new[] { $"DROP DATABASE IF EXISTS \"{name}\" WITH (FORCE)", $"CREATE DATABASE \"{name}\"" })
        {
            await using var command = new Npgsql.NpgsqlCommand(sql, admin);
            await command.ExecuteNonQueryAsync();
        }
    }

    [PostgresFact]
    public async Task TwoSimultaneousClaims_ProduceExactlyOneBooking()
    {
        var connection = Environment.GetEnvironmentVariable(PostgresFactAttribute.Variable)!;

        await RecreateDatabase(connection);
        using (var admin = new ServiceHarness(Postgres(connection)))
        {
            // The database already exists, so EnsureCreated only builds the tables from the model (including the filtered unique index).
            await admin.Context.Database.EnsureCreatedAsync();
        }

        using var world = new Scenario(Postgres(connection));
        var (_, secondUser) = world.AddNurse("Dana", "Second");
        var shiftId = await world.PostShift(claimMode: ClaimModeConstants.InstantBook);

        using var otherHarness = new ServiceHarness(Postgres(connection));
        otherHarness.SignInAs(secondUser);
        world.As(world.NurseUser);

        var results = await Task.WhenAll(
            Attempt(() => world.H.Get<IBookingService>().Claim(shiftId)),
            Attempt(() => otherHarness.Get<IBookingService>().Claim(shiftId)));

        Assert.Equal(1, results.Count(x => x is null));
        Assert.Single(results.Where(x => x is not null), x => x is EntityExistsException);
        Assert.Equal(1, await world.Context.Booking.CountAsync(x => x.ShiftId == shiftId));
    }

    private static async Task<Exception?> Attempt(Func<Task> action)
    {
        try
        {
            await Task.Yield();
            await action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }
}
