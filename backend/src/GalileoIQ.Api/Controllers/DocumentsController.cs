using GalileoIQ.Api.Extensions;
using GalileoIQ.Application.Contracts.Documents;
using GalileoIQ.Application.Interfaces;
using GalileoIQ.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GalileoIQ.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/documents")]
public class DocumentsController(IDocumentService documentService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<DocumentListItemDto>>> List(
        [FromQuery] string? query,
        [FromQuery] DocumentCategory? category,
        [FromQuery] DocumentStatus? status,
        CancellationToken cancellationToken)
    {
        return Ok(await documentService.GetDocumentsAsync(query, category, status, cancellationToken));
    }

    [HttpGet("{documentId:guid}")]
    public async Task<ActionResult<DocumentDetailDto>> Get(Guid documentId, CancellationToken cancellationToken)
    {
        var document = await documentService.GetDocumentAsync(documentId, cancellationToken);
        return document is null ? NotFound() : Ok(document);
    }

    [HttpPost]
    public async Task<ActionResult<DocumentDetailDto>> Create(
        [FromBody] CreateDocumentDto request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Title) || string.IsNullOrWhiteSpace(request.SourceText))
        {
            return BadRequest(new { message = "Title and source text are required." });
        }

        var created = await documentService.CreateDocumentAsync(User.GetUserId(), request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { documentId = created.Id }, created);
    }

    [HttpPost("{documentId:guid}/ask")]
    public async Task<ActionResult<AskAnswerDto>> Ask(
        Guid documentId,
        [FromBody] AskQuestionDto request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Question))
        {
            return BadRequest(new { message = "A question is required." });
        }

        var answer = await documentService.AskQuestionAsync(documentId, request, cancellationToken);
        return answer is null ? NotFound() : Ok(answer);
    }

    [HttpGet("{documentId:guid}/compare")]
    public async Task<ActionResult<DocumentComparisonDto>> Compare(
        Guid documentId,
        [FromQuery] Guid? leftVersionId,
        [FromQuery] Guid? rightVersionId,
        CancellationToken cancellationToken)
    {
        var comparison = await documentService.CompareVersionsAsync(documentId, leftVersionId, rightVersionId, cancellationToken);
        return comparison is null ? NotFound() : Ok(comparison);
    }
}
