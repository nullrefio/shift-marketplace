using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.CredentialDocument.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.CredentialDocument.Utilities;

public static class Extensions
{
    public static CredentialDocumentModel ToModel(this DbEntity.CredentialDocument d) => new()
    {
        DocumentId = d.Id, ClinicianId = d.ClinicianId, ClinicianName = $"{d.Clinician.FirstName} {d.Clinician.LastName}", ClinicianDiscipline = d.Clinician.Discipline,
        CredentialType = d.CredentialType, Certification = d.Certification, Discipline = d.Discipline, State = d.State,
        ExpiresOn = d.ExpiresOn is null ? null : LocalDate.FromDateOnly(d.ExpiresOn.Value),
        FileName = d.FileName, ContentType = d.ContentType, SizeBytes = d.SizeBytes, Status = d.Status,
        UploadedUtc = DateTime.SpecifyKind(d.UploadedTimestamp, DateTimeKind.Utc),
        ReviewedUtc = d.ReviewedTimestamp is null ? null : DateTime.SpecifyKind(d.ReviewedTimestamp.Value, DateTimeKind.Utc),
        RejectReason = d.RejectReason,
    };
}
