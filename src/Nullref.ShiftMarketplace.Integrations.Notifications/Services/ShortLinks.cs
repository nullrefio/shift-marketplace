namespace Nullref.ShiftMarketplace.Integrations.Notifications.Services;

/// <summary>The short code in a text message's link. One per shift; the same code is returned every time.</summary>
public interface IShortLinks
{
    Task<string> ForShift(Guid shiftId);
}

[ScopedLifetime]
public sealed class ShortLinks : IShortLinks
{
    private const string Alphabet = "abcdefghijkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    private const int CodeLength = 8;

    private readonly DataContext _context;
    private readonly Dictionary<Guid, string> _codes = [];

    public ShortLinks(DataContext context)
    {
        _context = context.ThrowIfArgumentNull();
    }

    public async Task<string> ForShift(Guid shiftId)
    {
        // A fan-out to many clinicians asks for the same shift again and again: remember the answer for this scope.
        if (_codes.TryGetValue(shiftId, out var known)) return known;
        return _codes[shiftId] = await Find(shiftId);
    }

    private async Task<string> Find(Guid shiftId)
    {
        var existing = await _context.ShortLink.AsNoTracking().Where(x => x.ShiftId == shiftId).Select(x => x.Code).FirstOrDefaultAsync();
        if (existing is not null) return existing;

        for (var attempt = 0; attempt < 5; attempt++)
        {
            var code = NewCode();
            if (await _context.ShortLink.AnyAsync(x => x.Code == code)) continue;

            _context.AddItem(new DbEntity.ShortLink { Code = code, ShiftId = shiftId });
            try
            {
                await _context.SaveChangesAsync();
                return code;
            }
            catch (DbUpdateException)
            {
                // Another send created this shift's link first. Forget ours and read theirs.
                foreach (var entry in _context.ChangeTracker.Entries<DbEntity.ShortLink>().ToList())
                    entry.State = EntityState.Detached;
                var winner = await _context.ShortLink.AsNoTracking().Where(x => x.ShiftId == shiftId).Select(x => x.Code).FirstOrDefaultAsync();
                if (winner is not null) return winner;
            }
        }

        throw new InvalidOperationException("Could not create a short link");
    }

    /// <summary>Eight characters from an alphabet without look-alikes (no 0/O, 1/l/I).</summary>
    internal static string NewCode()
        => string.Create(CodeLength, 0, (span, _) =>
        {
            for (var i = 0; i < span.Length; i++)
                span[i] = Alphabet[System.Security.Cryptography.RandomNumberGenerator.GetInt32(Alphabet.Length)];
        });
}
