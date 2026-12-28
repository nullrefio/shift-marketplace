using Microsoft.EntityFrameworkCore;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.CredentialDocument.Services;

/// <summary>Holds the bytes of uploaded files. Internal to the service layer, so it is not a <c>*Service</c>.</summary>
public interface IDocumentStore
{
    Task Save(Guid key, byte[] content);

    Task<byte[]?> Load(Guid key);
}

/// <summary>
/// TODO(phase5-stub:DOC-STORAGE): keeps the file in a database row (<c>stored_document</c>, at most 5 MB, checked by the caller). Real storage is an
/// object store with encryption at rest, a malware scan before a file can be opened, and a retention rule.
/// </summary>
[ScopedLifetime]
public class DocumentStore : ServiceBase, IDocumentStore
{
    public DocumentStore(IServiceConfiguration serviceConfiguration)
        : base(serviceConfiguration)
    {
    }

    public async Task Save(Guid key, byte[] content)
    {
        _context.AddItem(new DbEntity.StoredDocument(key) { Content = content });
        await _context.SaveChangesAsync();
    }

    public async Task<byte[]?> Load(Guid key)
        => await _context.StoredDocument.AsNoTracking().Where(x => x.Id == key).Select(x => x.Content).FirstOrDefaultAsync();
}
