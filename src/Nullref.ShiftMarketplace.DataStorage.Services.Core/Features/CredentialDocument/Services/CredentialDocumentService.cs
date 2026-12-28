using Microsoft.EntityFrameworkCore;
using NodaTime;
using Nullref.Common.ModelBases.Exceptions;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Audit.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.CredentialDocument.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.CredentialDocument.Utilities;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.CredentialDocument.Services;

public interface ICredentialDocumentService
{
    [QueryMethod]
    Task<List<CredentialDocumentModel>> List(Guid clinicianId);
    /// <summary>The file itself. Opening one is written to the audit log.</summary>
    [QueryMethod("File")]
    Task<DocumentFileModel> Open(Guid clinicianId, Guid documentId);
    [CommandMethod]
    Task<CredentialDocumentModel> Upload(Guid clinicianId, CreateCredentialDocumentModel model);
    /// <summary>The staff queue.</summary>
    [QueryMethod("Review")]
    Task<List<CredentialDocumentModel>> ListReview(CredentialReviewFilterModel filter);
    [CommandMethod]
    Task<CredentialDocumentModel> Approve(Guid documentId, SaveCredentialApprovalModel model);
    [CommandMethod]
    Task<CredentialDocumentModel> Reject(Guid documentId, SaveCredentialRejectionModel model);
}

/// <summary>
/// Credential uploads and their review. A clinician uploads a photo or PDF and says what it shows; staff with
/// <c>ClinicianManage</c> approve it, which writes (or renews) the credential row the eligibility engine reads, or turn it down with a reason. The file
/// is behind <see cref="IDocumentStore"/> (stub DOC-STORAGE). A clinician sees only their own documents; opening one is audited.
/// </summary>
[ScopedLifetime]
public class CredentialDocumentService : ServiceBase, ICredentialDocumentService
{
    private const int ReviewLimit = 200;

    private readonly IDocumentStore _store;
    private readonly INotificationService _notifications;
    private readonly IAuditRecorder _audit;

    public CredentialDocumentService(IServiceConfiguration serviceConfiguration, IDocumentStore store, INotificationService notifications, IAuditRecorder audit)
        : base(serviceConfiguration)
    {
        _store = store.ThrowIfArgumentNull();
        _notifications = notifications.ThrowIfArgumentNull();
        _audit = audit.ThrowIfArgumentNull();
    }

    public async Task<List<CredentialDocumentModel>> List(Guid clinicianId)
    {
        await RequireClinicianAccess(clinicianId, write: false);
        var items = await Query().Where(x => x.ClinicianId == clinicianId).OrderByDescending(x => x.UploadedTimestamp).ToListAsync();
        return items.Select(x => x.ToModel()).ToList();
    }

    public async Task<DocumentFileModel> Open(Guid clinicianId, Guid documentId)
    {
        await RequireClinicianAccess(clinicianId, write: false);
        var document = await _context.CredentialDocument.AsNoTracking().FirstOrDefaultAsync(x => x.Id == documentId && x.ClinicianId == clinicianId)
            .ThrowIfNotFoundAsync(nameof(_context.CredentialDocument));
        var content = await _store.Load(document.StorageKey) ?? throw new EntityNotFoundException(nameof(_context.StoredDocument));

        await _audit.RecordRead(nameof(DbEntity.CredentialDocument), document.Id, null, $"Opened {document.FileName}");
        return new DocumentFileModel { FileName = document.FileName, ContentType = document.ContentType, Content = content };
    }

    public async Task<CredentialDocumentModel> Upload(Guid clinicianId, CreateCredentialDocumentModel model)
    {
        model.Validate();
        await RequireClinicianAccess(clinicianId, write: true);
        await _context.Clinician.AsNoTracking().FirstOrDefaultAsync(x => x.Id == clinicianId).ThrowIfNotFoundAsync(nameof(_context.Clinician));

        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(model.ContentBase64);
        }
        catch (FormatException)
        {
            throw new RequestValidationException(nameof(model.ContentBase64), "That file could not be read. Choose it again.");
        }

        if (bytes.Length == 0)
            throw new RequestValidationException(nameof(model.ContentBase64), "That file is empty.");
        if (bytes.Length > DocumentFiles.MaxBytes)
            throw new RequestValidationException(nameof(model.ContentBase64), "That file is larger than 5 MB.");
        var contentType = DocumentFiles.Detect(bytes)
            ?? throw new RequestValidationException(nameof(model.ContentBase64), "Upload a PDF, PNG or JPEG.");
        if (model.ExpiresOn is { } expires && expires.ToDateOnly() <= DateOnly.FromDateTime(_dateService.CurrentDate))
            throw new RequestValidationException(nameof(model.ExpiresOn), "That credential has already expired. Upload a current one.");

        var document = new DbEntity.CredentialDocument
        {
            ClinicianId = clinicianId, CredentialType = model.CredentialType, Certification = model.Certification, Discipline = model.Discipline,
            State = model.State?.ToUpperInvariant(), ExpiresOn = model.ExpiresOn?.ToDateOnly(), FileName = DocumentFiles.SafeName(model.FileName), ContentType = contentType,
            SizeBytes = bytes.Length, StorageKey = Guid.NewGuid(), Status = CredentialDocumentStatusConstants.Pending, UploadedTimestamp = _dateService.CurrentDate,
        };
        await _store.Save(document.StorageKey, bytes);
        _context.AddItem(document);
        await _context.SaveChangesAsync();
        return (await Query().FirstAsync(x => x.Id == document.Id)).ToModel();
    }

    public async Task<List<CredentialDocumentModel>> ListReview(CredentialReviewFilterModel filter)
    {
        await RequirePermission(PermissionConstants.ClinicianManage);
        var status = filter.Status ?? CredentialDocumentStatusConstants.Pending;
        var items = await Query().Where(x => x.Status == status).OrderBy(x => x.UploadedTimestamp).Take(ReviewLimit).ToListAsync();
        return items.Select(x => x.ToModel()).ToList();
    }

    public async Task<CredentialDocumentModel> Approve(Guid documentId, SaveCredentialApprovalModel model)
    {
        model.Validate();
        var reviewer = await RequirePermission(PermissionConstants.ClinicianManage);
        var document = await _context.CredentialDocument.FirstOrDefaultAsync(x => x.Id == documentId).ThrowIfNotFoundAsync(nameof(_context.CredentialDocument));
        if (document.Status != CredentialDocumentStatusConstants.Pending)
            throw new EntityExistsException(nameof(_context.CredentialDocument));

        var expires = model.ExpiresOn?.ToDateOnly() ?? document.ExpiresOn;
        var needsExpiry = document.CredentialType is CredentialTypeConstants.StateLicense or CredentialTypeConstants.MultistateLicense or CredentialTypeConstants.Certification;
        if (needsExpiry && expires is null)
            throw new RequestValidationException(nameof(model.ExpiresOn), "Enter the expiry date shown on the document.");
        if (expires is not null && expires <= DateOnly.FromDateTime(_dateService.CurrentDate))
            throw new RequestValidationException(nameof(model.ExpiresOn), "That expiry date has passed, so it cannot make the clinician eligible.");

        // TODO(phase5-stub:CREDENTIAL-VERIFY): the reviewer's read of the document stands in for primary-source verification, which moves to Credential Vault (step 18).
        var snapshot = await _context.ClinicianCredentialSnapshot.FirstOrDefaultAsync(x => x.ClinicianId == document.ClinicianId && x.CredentialType == document.CredentialType
            && x.Certification == document.Certification && x.Discipline == document.Discipline && x.State == document.State);
        if (snapshot is null)
        {
            snapshot = new DbEntity.ClinicianCredentialSnapshot
            {
                ClinicianId = document.ClinicianId, CredentialType = document.CredentialType, Certification = document.Certification, Discipline = document.Discipline, State = document.State,
            };
            _context.AddItem(snapshot);
        }

        if (snapshot.ExpiresOn != expires)
            snapshot.LastReminderDays = null;
        snapshot.ExpiresOn = expires;
        snapshot.Status = CredentialStatusConstants.Current;
        snapshot.SourceNote = $"Reviewed from the uploaded document {document.FileName}";

        document.Status = CredentialDocumentStatusConstants.Approved;
        document.ExpiresOn = expires;
        document.ReviewedByUserId = reviewer.Id;
        document.ReviewedTimestamp = _dateService.CurrentDate;
        document.CredentialId = snapshot.Id;
        await _context.SaveChangesAsync();

        await Tell(document, "Your credential was approved", $"We approved the {Describe(document)} you uploaded. It counts toward the shifts you can take.");
        return (await Query().FirstAsync(x => x.Id == documentId)).ToModel();
    }

    public async Task<CredentialDocumentModel> Reject(Guid documentId, SaveCredentialRejectionModel model)
    {
        model.Validate();
        var reviewer = await RequirePermission(PermissionConstants.ClinicianManage);
        var document = await _context.CredentialDocument.FirstOrDefaultAsync(x => x.Id == documentId).ThrowIfNotFoundAsync(nameof(_context.CredentialDocument));
        if (document.Status != CredentialDocumentStatusConstants.Pending)
            throw new EntityExistsException(nameof(_context.CredentialDocument));

        document.Status = CredentialDocumentStatusConstants.Rejected;
        document.RejectReason = model.Reason;
        document.ReviewedByUserId = reviewer.Id;
        document.ReviewedTimestamp = _dateService.CurrentDate;
        await _context.SaveChangesAsync();

        await Tell(document, "Your credential was turned down", $"We could not accept the {Describe(document)} you uploaded: {model.Reason} Upload it again when it is fixed.");
        return (await Query().FirstAsync(x => x.Id == documentId)).ToModel();
    }

    private async Task Tell(DbEntity.CredentialDocument document, string subject, string body)
    {
        var c = await _context.Clinician.AsNoTracking().FirstAsync(x => x.Id == document.ClinicianId);
        await _notifications.Send(new NotificationRequest(NotificationKindConstants.CredentialReviewed, c.Id, c.AppUserId, null, $"{c.FirstName} {c.LastName}", c.Email, subject, body));
    }

    private static string Describe(DbEntity.CredentialDocument d) => d.CredentialType switch
    {
        CredentialTypeConstants.Certification => $"{d.Certification?.ToString().ToUpperInvariant()} certification",
        CredentialTypeConstants.StateLicense or CredentialTypeConstants.MultistateLicense => $"{d.State} license",
        _ => "credential",
    };

    private IQueryable<DbEntity.CredentialDocument> Query() => _context.CredentialDocument.AsNoTracking().Include(x => x.Clinician);

}
