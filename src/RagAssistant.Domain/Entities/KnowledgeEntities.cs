namespace RagAssistant.Domain.Entities;

public sealed record KnowledgeDocument(
    Guid Id,
    string Title,
    string Source,
    string Content,
    DateTimeOffset IngestedAtUtc);

public sealed record DocumentChunk(
    Guid ChunkId,
    Guid DocumentId,
    string Title,
    string Source,
    int ChunkIndex,
    string Text,
    float[] Embedding);

public sealed record IngestionJob(
    Guid JobId,
    string Title,
    string Source,
    string Content,
    DateTimeOffset EnqueuedAtUtc);
