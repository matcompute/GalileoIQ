using GalileoIQ.Application.Contracts.Documents;
using GalileoIQ.Application.Interfaces;
using GalileoIQ.Domain.Entities;
using GalileoIQ.Domain.Enums;
using GalileoIQ.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GalileoIQ.Infrastructure.Services;

public class DocumentService(GalileoIQDbContext dbContext) : IDocumentService
{
    public async Task<IReadOnlyList<DocumentListItemDto>> GetDocumentsAsync(
        string? query,
        DocumentCategory? category,
        DocumentStatus? status,
        CancellationToken cancellationToken)
    {
        var documents = await LoadDocumentsQuery()
            .Where(document => !category.HasValue || document.Category == category.Value)
            .Where(document => !status.HasValue || document.Status == status.Value)
            .ToListAsync(cancellationToken);

        var filtered = string.IsNullOrWhiteSpace(query)
            ? documents
            : documents.Where(document =>
                    DocumentAnalysisEngine.ScoreDocument(
                        document.Title,
                        document.Counterparty,
                        document.Tags,
                        LatestVersion(document).SourceText,
                        query) > 0)
                .ToList();

        return filtered
            .Select(MapDocumentListItem)
            .OrderByDescending(document => document.HighRiskCount)
            .ThenByDescending(document => document.UploadedAtUtc)
            .ToList();
    }

    public async Task<DocumentDetailDto?> GetDocumentAsync(Guid documentId, CancellationToken cancellationToken)
    {
        var document = await LoadDocumentsQuery()
            .SingleOrDefaultAsync(item => item.Id == documentId, cancellationToken);

        return document is null ? null : MapDocumentDetail(document);
    }

    public async Task<DocumentDetailDto> CreateDocumentAsync(Guid userId, CreateDocumentDto request, CancellationToken cancellationToken)
    {
        var user = await dbContext.Users.SingleAsync(item => item.Id == userId, cancellationToken);
        var now = DateTime.UtcNow;
        var analysis = DocumentAnalysisEngine.Analyze(
            request.SourceText,
            request.EffectiveDateUtc,
            request.ExpirationDateUtc,
            request.Counterparty,
            request.Category,
            now);

        var version = new DocumentVersion
        {
            VersionNumber = 1,
            UploadedAtUtc = now,
            UploadedByUserId = user.Id,
            SourceText = request.SourceText.Trim(),
            Summary = analysis.Summary
        };

        foreach (var field in analysis.Fields)
        {
            version.ExtractedFields.Add(new ExtractedField
            {
                FieldName = field.FieldName,
                FieldValue = field.FieldValue,
                ConfidenceScore = field.ConfidenceScore,
                SourceSnippet = field.SourceSnippet
            });
        }

        foreach (var risk in analysis.Risks)
        {
            version.RiskFlags.Add(new RiskFlag
            {
                Severity = risk.Severity,
                Type = risk.Type,
                Message = risk.Message,
                SourceSnippet = risk.SourceSnippet,
                CreatedAtUtc = now
            });
        }

        var document = new DocumentRecord
        {
            Title = request.Title.Trim(),
            Category = request.Category,
            Counterparty = request.Counterparty.Trim(),
            OwnerUserId = user.Id,
            Status = version.RiskFlags.Any(flag => flag.Severity == RiskSeverity.High)
                ? DocumentStatus.NeedsReview
                : DocumentStatus.Ready,
            UploadedAtUtc = now,
            EffectiveDateUtc = request.EffectiveDateUtc,
            ExpirationDateUtc = request.ExpirationDateUtc,
            Tags = string.Join(", ", request.Tags.Where(tag => !string.IsNullOrWhiteSpace(tag)).Select(tag => tag.Trim())),
            Summary = analysis.Summary
        };

        document.Versions.Add(version);

        dbContext.Documents.Add(document);
        await dbContext.SaveChangesAsync(cancellationToken);

        return await GetDocumentAsync(document.Id, cancellationToken)
               ?? throw new InvalidOperationException("GalileoIQ could not reload the created document.");
    }

    public async Task<AskAnswerDto?> AskQuestionAsync(Guid documentId, AskQuestionDto request, CancellationToken cancellationToken)
    {
        var document = await LoadDocumentsQuery()
            .SingleOrDefaultAsync(item => item.Id == documentId, cancellationToken);

        if (document is null)
        {
            return null;
        }

        var latestVersion = LatestVersion(document);
        var citations = DocumentAnalysisEngine.FindTopSnippets(latestVersion.SourceText, request.Question, 3);
        var extracted = latestVersion.ExtractedFields
            .Select(field => new DocumentAnalysisEngine.ExtractedFieldSeed(
                field.FieldName,
                field.FieldValue,
                field.ConfidenceScore,
                field.SourceSnippet))
            .ToList();

        return new AskAnswerDto
        {
            Answer = DocumentAnalysisEngine.BuildGroundedAnswer(request.Question, extracted, citations),
            Citations = citations.Select(snippet => new CitationDto
            {
                VersionId = latestVersion.Id,
                Label = $"Version {latestVersion.VersionNumber}",
                Snippet = snippet
            }).ToList()
        };
    }

    public async Task<IReadOnlyList<SearchResultDto>> SearchAsync(string query, CancellationToken cancellationToken)
    {
        var documents = await LoadDocumentsQuery().ToListAsync(cancellationToken);

        return documents
            .Select(document =>
            {
                var latestVersion = LatestVersion(document);
                var score = DocumentAnalysisEngine.ScoreDocument(
                    document.Title,
                    document.Counterparty,
                    document.Tags,
                    latestVersion.SourceText,
                    query);

                return new SearchResultDto
                {
                    DocumentId = document.Id,
                    VersionId = latestVersion.Id,
                    Title = document.Title,
                    Category = document.Category,
                    Counterparty = document.Counterparty,
                    Score = score,
                    Snippet = DocumentAnalysisEngine.FindSnippet(latestVersion.SourceText, query)
                };
            })
            .Where(result => result.Score > 0)
            .OrderByDescending(result => result.Score)
            .ThenBy(result => result.Title)
            .Take(8)
            .ToList();
    }

    public async Task<DocumentComparisonDto?> CompareVersionsAsync(
        Guid documentId,
        Guid? leftVersionId,
        Guid? rightVersionId,
        CancellationToken cancellationToken)
    {
        var document = await LoadDocumentsQuery()
            .SingleOrDefaultAsync(item => item.Id == documentId, cancellationToken);

        if (document is null)
        {
            return null;
        }

        var versions = document.Versions.OrderBy(version => version.VersionNumber).ToList();
        if (versions.Count < 2)
        {
            return null;
        }

        var right = rightVersionId.HasValue
            ? versions.SingleOrDefault(version => version.Id == rightVersionId.Value)
            : versions[^1];
        var left = leftVersionId.HasValue
            ? versions.SingleOrDefault(version => version.Id == leftVersionId.Value)
            : versions[^2];

        if (left is null || right is null)
        {
            return null;
        }

        var comparison = DocumentAnalysisEngine.CompareVersions(left.SourceText, right.SourceText);

        return new DocumentComparisonDto
        {
            DocumentId = document.Id,
            Title = document.Title,
            LeftVersion = MapVersion(left),
            RightVersion = MapVersion(right),
            Overview = comparison.Overview,
            Changes = comparison.Changes.Select(change => new ComparisonChangeDto
            {
                ChangeType = change.ChangeType,
                Content = change.Content
            }).ToList()
        };
    }

    private IQueryable<DocumentRecord> LoadDocumentsQuery()
    {
        return dbContext.Documents
            .AsNoTracking()
            .AsSplitQuery()
            .Include(document => document.Owner)
            .Include(document => document.Versions)
                .ThenInclude(version => version.ExtractedFields)
            .Include(document => document.Versions)
                .ThenInclude(version => version.RiskFlags);
    }

    private static DocumentListItemDto MapDocumentListItem(DocumentRecord document)
    {
        var latestVersion = LatestVersion(document);
        return new DocumentListItemDto
        {
            Id = document.Id,
            Title = document.Title,
            Category = document.Category,
            Counterparty = document.Counterparty,
            Status = document.Status,
            Summary = document.Summary,
            Tags = ParseTags(document.Tags),
            OwnerName = document.Owner.FullName,
            UploadedAtUtc = document.UploadedAtUtc,
            EffectiveDateUtc = document.EffectiveDateUtc,
            ExpirationDateUtc = document.ExpirationDateUtc,
            VersionCount = document.Versions.Count,
            HighRiskCount = latestVersion.RiskFlags.Count(flag => flag.Severity == RiskSeverity.High)
        };
    }

    private static DocumentDetailDto MapDocumentDetail(DocumentRecord document)
    {
        var latestVersion = LatestVersion(document);
        return new DocumentDetailDto
        {
            Id = document.Id,
            Title = document.Title,
            Category = document.Category,
            Counterparty = document.Counterparty,
            Status = document.Status,
            Summary = document.Summary,
            Tags = ParseTags(document.Tags),
            OwnerName = document.Owner.FullName,
            UploadedAtUtc = document.UploadedAtUtc,
            EffectiveDateUtc = document.EffectiveDateUtc,
            ExpirationDateUtc = document.ExpirationDateUtc,
            VersionCount = document.Versions.Count,
            HighRiskCount = latestVersion.RiskFlags.Count(flag => flag.Severity == RiskSeverity.High),
            CurrentVersionId = latestVersion.Id,
            SourceText = latestVersion.SourceText,
            Versions = document.Versions
                .OrderByDescending(version => version.VersionNumber)
                .Select(MapVersion)
                .ToList(),
            ExtractedFields = latestVersion.ExtractedFields
                .OrderBy(field => field.FieldName)
                .Select(field => new ExtractedFieldDto
                {
                    FieldName = field.FieldName,
                    FieldValue = field.FieldValue,
                    ConfidenceScore = field.ConfidenceScore,
                    SourceSnippet = field.SourceSnippet
                })
                .ToList(),
            RiskFlags = latestVersion.RiskFlags
                .OrderByDescending(flag => flag.Severity)
                .Select(flag => new RiskFlagDto
                {
                    Severity = flag.Severity,
                    Type = flag.Type,
                    Message = flag.Message,
                    SourceSnippet = flag.SourceSnippet
                })
                .ToList()
        };
    }

    private static DocumentVersionDto MapVersion(DocumentVersion version)
    {
        return new DocumentVersionDto
        {
            Id = version.Id,
            VersionNumber = version.VersionNumber,
            UploadedAtUtc = version.UploadedAtUtc,
            Summary = version.Summary
        };
    }

    private static DocumentVersion LatestVersion(DocumentRecord document)
    {
        return document.Versions.OrderByDescending(version => version.VersionNumber).First();
    }

    private static List<string> ParseTags(string rawTags)
    {
        return rawTags
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .ToList();
    }
}
