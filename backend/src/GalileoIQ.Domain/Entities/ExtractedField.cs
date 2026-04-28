namespace GalileoIQ.Domain.Entities;

public class ExtractedField
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DocumentVersionId { get; set; }
    public DocumentVersion DocumentVersion { get; set; } = null!;
    public string FieldName { get; set; } = string.Empty;
    public string FieldValue { get; set; } = string.Empty;
    public double ConfidenceScore { get; set; }
    public string SourceSnippet { get; set; } = string.Empty;
}
