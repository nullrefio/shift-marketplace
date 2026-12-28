using System.Text.Json;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Eligibility.Utilities;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Compliance.Utilities;

/// <summary>One credential as it stood when the booking was made.</summary>
public sealed record SnapshotCredential(
    CredentialTypeConstants Type, CertificationConstants? Certification, DisciplineConstants? Discipline, string? State, DateOnly? ExpiresOn);

/// <summary>What the eligibility check found, kept on the booking so the compliance export shows what was valid then.</summary>
public sealed record EligibilitySnapshotData(
    DateTime CheckedAt, DateOnly ValidOn, List<EligibilityRequirementConstants> Met, List<SnapshotCredential> Credentials);

public static class EligibilitySnapshot
{
    public static string ToJson(EligibilityResult result, DateTime checkedAt)
        => JsonSerializer.Serialize(new EligibilitySnapshotData(
            checkedAt, result.CredentialsCheckedOn, [.. result.Met],
            result.ValidCredentials.Select(x => new SnapshotCredential(x.CredentialType, x.Certification, x.Discipline, x.State, x.ExpiresOn)).ToList()));

    public static EligibilitySnapshotData? FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try { return JsonSerializer.Deserialize<EligibilitySnapshotData>(json); }
        catch (JsonException) { return null; }
    }
}
