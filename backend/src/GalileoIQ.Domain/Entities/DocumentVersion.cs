namespace GalileoIQ.Domain.Entities;

public class DocumentVersion
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DocumentRecordId { get; set; }
    public DocumentRecord DocumentRecord { get; set; } = null!;
    public int VersionNumber { get; set; }
    public DateTime UploadedAtUtc { get; set; } = DateTime.UtcNow;
    public Guid UploadedByUserId { get; set; }
    public AppUser UploadedByUser { get; set; } = null!;
    public string SourceText { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;

    public ICollection<ExtractedField> ExtractedFields { get; set; } = new List<ExtractedField>();
    public ICollection<RiskFlag> RiskFlags { get; set; } = new List<RiskFlag>();
}
