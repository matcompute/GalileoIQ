using GalileoIQ.Domain.Enums;

namespace GalileoIQ.Domain.Entities;

public class DocumentRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = string.Empty;
    public DocumentCategory Category { get; set; }
    public Guid OwnerUserId { get; set; }
    public AppUser Owner { get; set; } = null!;
    public string Counterparty { get; set; } = string.Empty;
    public DocumentStatus Status { get; set; } = DocumentStatus.Ready;
    public DateTime UploadedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? EffectiveDateUtc { get; set; }
    public DateTime? ExpirationDateUtc { get; set; }
    public string Tags { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;

    public ICollection<DocumentVersion> Versions { get; set; } = new List<DocumentVersion>();
}
