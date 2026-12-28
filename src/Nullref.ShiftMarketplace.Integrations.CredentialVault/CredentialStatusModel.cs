namespace Nullref.ShiftMarketplace.Integrations.CredentialVault;

/// <summary>
/// One credential as Credential Vault (or its local stand-in) reports it. Eligibility compares <see cref="ExpiresOn"/> to the
/// <b>shift's</b> date, never to today. Same shape as <c>clinician_credential_snapshot</c>, so the provider can be swapped.
/// </summary>
public sealed record CredentialStatusModel(
    CredentialTypeConstants CredentialType,
    CertificationConstants? Certification,
    DisciplineConstants? Discipline,
    string? State,
    DateOnly? ExpiresOn,
    CredentialStatusConstants Status);
