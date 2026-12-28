using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Credential.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Credential.Utilities;

public static class Extensions
{
    public static CredentialModel ToModel(this DbEntity.ClinicianCredentialSnapshot item) => new()
    {
        CredentialId = item.Id,
        CredentialType = item.CredentialType,
        Certification = item.Certification,
        Discipline = item.Discipline,
        State = item.State,
        ExpiresOn = item.ExpiresOn is null ? null : LocalDate.FromDateOnly(item.ExpiresOn.Value),
        Status = item.Status,
        SourceNote = item.SourceNote,
    };
}
