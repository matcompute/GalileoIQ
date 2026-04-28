using GalileoIQ.Application.Contracts.Documents;
using GalileoIQ.Domain.Enums;

namespace GalileoIQ.Application.Interfaces;

public interface IDocumentService
{
    Task<IReadOnlyList<DocumentListItemDto>> GetDocumentsAsync(
        string? query,
        DocumentCategory? category,
        DocumentStatus? status,
        CancellationToken cancellationToken);

    Task<DocumentDetailDto?> GetDocumentAsync(Guid documentId, CancellationToken cancellationToken);
    Task<DocumentDetailDto> CreateDocumentAsync(Guid userId, CreateDocumentDto request, CancellationToken cancellationToken);
    Task<AskAnswerDto?> AskQuestionAsync(Guid documentId, AskQuestionDto request, CancellationToken cancellationToken);
    Task<IReadOnlyList<SearchResultDto>> SearchAsync(string query, CancellationToken cancellationToken);
    Task<DocumentComparisonDto?> CompareVersionsAsync(
        Guid documentId,
        Guid? leftVersionId,
        Guid? rightVersionId,
        CancellationToken cancellationToken);
}
