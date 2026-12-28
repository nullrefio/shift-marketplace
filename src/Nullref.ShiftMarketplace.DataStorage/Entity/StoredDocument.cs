namespace Nullref.ShiftMarketplace.DataStorage.Entity;

/// <summary>
/// File bytes held in the database (stub DOC-STORAGE). One row per stored file, keyed by the id <c>IDocumentStore</c> was given.
/// Object storage with a malware scan replaces this table.
/// </summary>
public class StoredDocument : AuditableEntityBase
{
    /// <summary>This entity has no string columns; the struct is here so every entity declares one (standards.md section 3).</summary>
    public readonly struct MaxLengthValues
    {
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    public StoredDocument()
    {
    }

    /// <summary>The key is the id <c>IDocumentStore</c> was given (standards.md section 3: another assembly sets a key through a constructor).</summary>
    public StoredDocument(Guid id)
    {
        Id = id == Guid.Empty ? throw new ArgumentException("A stored document needs a key.", nameof(id)) : id;
    }

    [Required]
    [MaxLength(5 * 1024 * 1024)]
    public byte[] Content { get; set; } = [];
}
