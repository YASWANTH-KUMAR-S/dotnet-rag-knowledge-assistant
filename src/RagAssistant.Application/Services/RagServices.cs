using RagAssistant.Application.Abstractions;
using RagAssistant.Application.DTOs;
using RagAssistant.Domain.Entities;
using RagAssistant.Domain.ValueObjects;

namespace RagAssistant.Application.Services;

public sealed class SlidingWindowTextChunker : ITextChunker
{
    public IReadOnlyList<string> Chunk(string content, int maxChars = 420, int overlapChars = 80)
    {
        if (string.IsNullOrWhiteSpace(content))
            return [];

        var normalized = string.Join(' ', content.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (normalized.Length <= maxChars)
            return [normalized];

        var chunks = new List<string>();
        var step = Math.Max(1, maxChars - Math.Clamp(overlapChars, 0, maxChars / 2));

        for (var start = 0; start < normalized.Length; start += step)
        {
            var len = Math.Min(maxChars, normalized.Length - start);
            chunks.Add(normalized.Substring(start, len).Trim());
            if (start + len >= normalized.Length)
                break;
        }

        return chunks;
    }
}

public sealed class RagService(
    ITextChunker chunker,
    IEmbeddingProvider embeddingProvider,
    IAnswerSynthesizer answerSynthesizer,
    IVectorStore vectorStore,
    IIngestionQueue queue) : IRagService
{
    public async Task<KnowledgeDocument> IngestImmediateAsync(IngestDocumentRequest request, CancellationToken cancellationToken = default)
    {
        var doc = new KnowledgeDocument(Guid.NewGuid(), request.Title.Trim(), request.Source.Trim(), request.Content.Trim(), DateTimeOffset.UtcNow);
        var parts = chunker.Chunk(doc.Content);
        var chunks = new List<DocumentChunk>(parts.Count);

        for (var i = 0; i < parts.Count; i++)
        {
            var vector = await embeddingProvider.EmbedAsync(parts[i], cancellationToken);
            chunks.Add(new DocumentChunk(Guid.NewGuid(), doc.Id, doc.Title, doc.Source, i, parts[i], vector));
        }

        vectorStore.UpsertDocument(doc, chunks);
        return doc;
    }

    public async Task<IngestAcceptedResponse> QueueIngestionAsync(IngestDocumentRequest request, CancellationToken cancellationToken = default)
    {
        var job = new IngestionJob(Guid.NewGuid(), request.Title.Trim(), request.Source.Trim(), request.Content.Trim(), DateTimeOffset.UtcNow);
        await queue.EnqueueAsync(job, cancellationToken);
        return new IngestAcceptedResponse(job.JobId, "Queued", "Document accepted for asynchronous chunking and embedding.");
    }

    public async Task<AskQuestionResponse> AskAsync(AskQuestionRequest request, CancellationToken cancellationToken = default)
    {
        var topK = Math.Clamp(request.TopK, 1, 8);
        var queryVector = await embeddingProvider.EmbedAsync(request.Question, cancellationToken);
        var matches = vectorStore.Search(queryVector, topK);

        var citations = matches
            .Select(m => new Citation(
                m.Chunk.DocumentId,
                m.Chunk.Title,
                m.Chunk.Source,
                m.Chunk.ChunkIndex,
                MathF.Round(m.Score, 4),
                m.Chunk.Text))
            .ToList();

        var answer = await answerSynthesizer.SynthesizeAsync(request.Question, citations, cancellationToken);
        return new AskQuestionResponse(answer, answerSynthesizer.ProviderName, citations);
    }

    public async Task<DuplicateCheckResponse> FindDuplicatesAsync(DuplicateCheckRequest request, CancellationToken cancellationToken = default)
    {
        var threshold = Math.Clamp(request.Threshold, 0.1f, 0.99f);
        var candidateVector = await embeddingProvider.EmbedAsync(request.Content, cancellationToken);

        var matches = new List<DuplicateMatch>();
        foreach (var doc in vectorStore.ListDocuments())
        {
            var bestScore = vectorStore.GetChunksByDocument(doc.Id)
                .Select(c => VectorMath.CosineSimilarity(candidateVector, c.Embedding))
                .DefaultIfEmpty(0f)
                .Max();

            if (bestScore >= threshold)
            {
                matches.Add(new DuplicateMatch(doc.Id, doc.Title, doc.Source, MathF.Round(bestScore, 4)));
            }
        }

        var ordered = matches.OrderByDescending(m => m.Similarity).ToList();
        return new DuplicateCheckResponse(ordered.Count > 0, threshold, ordered);
    }

    public IReadOnlyList<KnowledgeDocument> ListDocuments() => vectorStore.ListDocuments();
}
