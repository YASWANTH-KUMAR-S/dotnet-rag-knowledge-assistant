using System.Collections.Concurrent;
using RagAssistant.Application.Abstractions;
using RagAssistant.Domain.Entities;
using RagAssistant.Domain.ValueObjects;

namespace RagAssistant.Infrastructure.VectorStore;

/// <summary>
/// Thread-safe in-memory vector store implementing IVectorStore.
/// Ready to be swapped for MongoDB Atlas Vector Search, Qdrant, or pgvector via DI.
/// </summary>
public sealed class InMemoryVectorStore : IVectorStore
{
    private readonly ConcurrentDictionary<Guid, KnowledgeDocument> _documents = new();
    private readonly ConcurrentDictionary<Guid, List<DocumentChunk>> _chunksByDoc = new();

    public void UpsertDocument(KnowledgeDocument document, IReadOnlyList<DocumentChunk> chunks)
    {
        _documents[document.Id] = document;
        _chunksByDoc[document.Id] = [.. chunks];
    }

    public IReadOnlyList<(DocumentChunk Chunk, float Score)> Search(float[] queryVector, int topK)
    {
        return _chunksByDoc.Values
            .SelectMany(list => list)
            .Select(chunk => (Chunk: chunk, Score: VectorMath.CosineSimilarity(queryVector, chunk.Embedding)))
            .OrderByDescending(pair => pair.Score)
            .Take(topK)
            .ToList();
    }

    public IReadOnlyList<KnowledgeDocument> ListDocuments() =>
        _documents.Values.OrderByDescending(d => d.IngestedAtUtc).ToList();

    public IReadOnlyList<DocumentChunk> GetChunksByDocument(Guid documentId) =>
        _chunksByDoc.TryGetValue(documentId, out var chunks) ? chunks : [];
}
