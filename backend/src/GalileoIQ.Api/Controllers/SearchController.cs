using GalileoIQ.Application.Contracts.Documents;
using GalileoIQ.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GalileoIQ.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/search")]
public class SearchController(IDocumentService documentService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SearchResultDto>>> Search(
        [FromQuery] string query,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return BadRequest(new { message = "Query is required." });
        }

        return Ok(await documentService.SearchAsync(query, cancellationToken));
    }
}
