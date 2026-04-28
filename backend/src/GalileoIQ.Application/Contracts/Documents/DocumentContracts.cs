using GalileoIQ.Domain.Enums;

namespace GalileoIQ.Application.Contracts.Documents;

public class DocumentListItemDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public DocumentCategory Category { get; set; }
    public string Counterparty { get; set; } = string.Empty;
    public DocumentStatus Status { get; set; }
    public string Summary { get; set; } = string.Empty;
    public List<string> Tags { get; set; } = new();
    public string OwnerName { get; set; } = string.Empty;
    public DateTime UploadedAtUtc { get; set; }
    public DateTime? EffectiveDateUtc { get; set; }
    public DateTime? ExpirationDateUtc { get; set; }
    public int VersionCount { get; set; }
    public int HighRiskCount { get; set; }
}

public class DocumentDetailDto : DocumentListItemDto
{
    public Guid CurrentVersionId { get; set; }
    public List<DocumentVersionDto> Versions { get; set; } = new();
    public List<ExtractedFieldDto> ExtractedFields { get; set; } = new();
    public List<RiskFlagDto> RiskFlags { get; set; } = new();
    public string SourceText { get; set; } = string.Empty;
}

public class DocumentVersionDto
{
    public Guid Id { get; set; }
    public int VersionNumber { get; set; }
    public DateTime UploadedAtUtc { get; set; }
    public string Summary { get; set; } = string.Empty;
}

public class ExtractedFieldDto
{
    public string FieldName { get; set; } = string.Empty;
    public string FieldValue { get; set; } = string.Empty;
    public double ConfidenceScore { get; set; }
    public string SourceSnippet { get; set; } = string.Empty;
}

public class RiskFlagDto
{
    public RiskSeverity Severity { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string SourceSnippet { get; set; } = string.Empty;
}

public class CreateDocumentDto
{
    public string Title { get; set; } = string.Empty;
    public DocumentCategory Category { get; set; }
    public string Counterparty { get; set; } = string.Empty;
    public List<string> Tags { get; set; } = new();
    public DateTime? EffectiveDateUtc { get; set; }
    public DateTime? ExpirationDateUtc { get; set; }
    public string SourceText { get; set; } = string.Empty;
}

public class AskQuestionDto
{
    public string Question { get; set; } = string.Empty;
}

public class AskAnswerDto
{
    public string Answer { get; set; } = string.Empty;
    public List<CitationDto> Citations { get; set; } = new();
}

public class CitationDto
{
    public Guid VersionId { get; set; }
    public string Label { get; set; } = string.Empty;
    public string Snippet { get; set; } = string.Empty;
}

public class SearchResultDto
{
    public Guid DocumentId { get; set; }
    public Guid VersionId { get; set; }
    public string Title { get; set; } = string.Empty;
    public DocumentCategory Category { get; set; }
    public string Counterparty { get; set; } = string.Empty;
    public double Score { get; set; }
    public string Snippet { get; set; } = string.Empty;
}

public class DocumentComparisonDto
{
    public Guid DocumentId { get; set; }
    public string Title { get; set; } = string.Empty;
    public DocumentVersionDto LeftVersion { get; set; } = new();
    public DocumentVersionDto RightVersion { get; set; } = new();
    public string Overview { get; set; } = string.Empty;
    public List<ComparisonChangeDto> Changes { get; set; } = new();
}

public class ComparisonChangeDto
{
    public string ChangeType { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}
