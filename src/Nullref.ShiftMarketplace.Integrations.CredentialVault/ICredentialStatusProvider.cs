namespace Nullref.ShiftMarketplace.Integrations.CredentialVault;

/// <summary>
/// The marketplace's only source of credential truth (decision D5): it never keeps its own copy of credential status beyond the
/// stand-in. <b>Never throws.</b> When the source cannot be read it returns no credentials for the clinician, so eligibility fails
/// closed (a clinician is not offered a shift on the strength of a credential nobody could confirm).
/// </summary>
public interface ICredentialStatusProvider
{
    /// <summary>The credentials of each clinician. Every requested id has an entry, possibly empty.</summary>
    Task<Dictionary<Guid, List<CredentialStatusModel>>> GetCredentials(IReadOnlyCollection<Guid> clinicianIds);
}

/// <summary>
/// Which state pairs a multistate (compact) license covers. Mock data until the License Planner's tables exist
/// (<c>docs/step-1-decisions.md</c>); real member lists change by statute.
/// </summary>
public interface ICompactRegistry
{
    /// <summary>True when a multistate license issued by <paramref name="homeState"/> is valid in <paramref name="targetState"/> on <paramref name="date"/>.</summary>
    bool IsMultistateRoute(string homeState, string targetState, DateOnly date);
}
