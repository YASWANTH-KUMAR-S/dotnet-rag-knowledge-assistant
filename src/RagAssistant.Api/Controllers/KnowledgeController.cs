using Microsoft.AspNetCore.Mvc;
using RagAssistant.Application.Abstractions;
using RagAssistant.Application.DTOs;

namespace RagAssistant.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public sealed class KnowledgeController(IRagService ragService) : ControllerBase
{
    [HttpGet("documents")]
    public IActionResult ListDocuments() => Ok(ragService.ListDocuments());

    [HttpPost("ingest")]
    public async Task<IActionResult> IngestImmediate([FromBody] IngestDocumentRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Title) || string.IsNullOrWhiteSpace(request.Content))
            return BadRequest(new { error = "Title and Content are required." });

        var doc = await ragService.IngestImmediateAsync(request, cancellationToken);
        return Created($"/api/v1/knowledge/documents", doc);
    }

    [HttpPost("ingest/async")]
    public async Task<IActionResult> QueueIngestion([FromBody] IngestDocumentRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Title) || string.IsNullOrWhiteSpace(request.Content))
            return BadRequest(new { error = "Title and Content are required." });

        var accepted = await ragService.QueueIngestionAsync(request, cancellationToken);
        return Accepted(accepted);
    }

    [HttpPost("ask")]
    public async Task<IActionResult> Ask([FromBody] AskQuestionRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Question))
            return BadRequest(new { error = "Question is required." });

        return Ok(await ragService.AskAsync(request, cancellationToken));
    }

    [HttpPost("duplicates")]
    public async Task<IActionResult> FindDuplicates([FromBody] DuplicateCheckRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Content))
            return BadRequest(new { error = "Content is required." });

        return Ok(await ragService.FindDuplicatesAsync(request, cancellationToken));
    }
}
