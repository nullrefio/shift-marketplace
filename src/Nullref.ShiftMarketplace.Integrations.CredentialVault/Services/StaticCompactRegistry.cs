namespace Nullref.ShiftMarketplace.Integrations.CredentialVault.Services;

/// <summary>
/// <b>MOCK DATA, not authoritative.</b> An illustrative set of multistate-license member states so the eligibility engine's
/// compact route can be exercised. Real membership and effective dates must come from the License Planner's data
/// (as-of dated and sourced); do not rely on this list for anything real.
/// </summary>
[ScopedLifetime]
public sealed class StaticCompactRegistry : ICompactRegistry
{
    private static readonly HashSet<string> s_illustrativeMembers = new(StringComparer.OrdinalIgnoreCase)
    {
        "AZ", "CO", "FL", "GA", "IA", "ID", "IN", "KS", "MD", "ME", "MO", "MS", "NC", "ND", "NE", "NH",
        "NJ", "OH", "OK", "PA", "SC", "SD", "TN", "TX", "UT", "VA", "WI", "WY",
    };

    public bool IsMultistateRoute(string homeState, string targetState, DateOnly date)
        => s_illustrativeMembers.Contains(homeState) && s_illustrativeMembers.Contains(targetState);
}
