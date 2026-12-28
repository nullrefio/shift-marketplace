namespace Nullref.ShiftMarketplace.Integrations.CredentialVault.Services;

/// <summary>
/// The stand-in until Credential Vault has a hosted API: reads this project's own <c>clinician_credential_snapshot</c>.
/// Move <c>[ScopedLifetime]</c> to the real client and remove it here in the same commit (two registrations means last one wins).
/// </summary>
[ScopedLifetime]
public sealed class LocalCredentialStatusProvider : ICredentialStatusProvider
{
    private readonly DataContext _context;
    private readonly ILogger _logger;

    public LocalCredentialStatusProvider(DataContext context, ILoggerFactory loggerFactory)
    {
        _context = context.ThrowIfArgumentNull();
        _logger = loggerFactory.ThrowIfArgumentNull().CreateLogger<LocalCredentialStatusProvider>();
    }

    public async Task<Dictionary<Guid, List<CredentialStatusModel>>> GetCredentials(IReadOnlyCollection<Guid> clinicianIds)
    {
        var result = clinicianIds.Distinct().ToDictionary(x => x, _ => new List<CredentialStatusModel>());
        try
        {
            var rows = await _context.ClinicianCredentialSnapshot
                .AsNoTracking()
                .Where(x => clinicianIds.Contains(x.ClinicianId))
                .ToListAsync();

            foreach (var row in rows)
                result[row.ClinicianId].Add(new CredentialStatusModel(row.CredentialType, row.Certification, row.Discipline, row.State, row.ExpiresOn, row.Status));
        }
        catch (Exception exception)
        {
            // Never throws: fail closed with no credentials.
            _logger.LogError(exception, "Credential status could not be read; reporting none");
            foreach (var list in result.Values) list.Clear();
        }

        return result;
    }
}
