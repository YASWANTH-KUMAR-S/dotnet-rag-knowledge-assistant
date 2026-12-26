using RagAssistant.Application.DTOs;
using RagAssistant.Domain.Entities;

namespace RagAssistant.Application.Abstractions;

public interface ITextChunker
{
    IReadOnlyList<string> Chunk(string content, int maxChars = 420, int overlapChars = 80);
}

public interface IEmbeddingProvider
{
    string ProviderName { get; }
    Task<float[]> EmbedAsync(string text, CancellationToken cancellationToken = default);
}

public interface IAnswerSynthesizer
{
    string ProviderName { get; }
    Task<string> SynthesizeAsync(string question, IReadOnlyList<Citation> citations, CancellationToken cancellationToken = default);
}

public interface IVectorStore
{
    void UpsertDocument(KnowledgeDocument document, IReadOnlyList<DocumentChunk> chunks);
    IReadOnlyList<(DocumentChunk Chunk, float Score)> Search(float[] queryVector, int topK);
    IReadOnlyList<KnowledgeDocument> ListDocuments();
    IReadOnlyList<DocumentChunk> GetChunksByDocument(Guid documentId);
}

public interface IIngestionQueue
{
    ValueTask EnqueueAsync(IngestionJob job, CancellationToken cancellationToken = default);
    IAsyncEnumerable<IngestionJob> DequeueAllAsync(CancellationToken cancellationToken);
}

public interface IRagService
{
    Task<KnowledgeDocument> IngestImmediateAsync(IngestDocumentRequest request, CancellationToken cancellationToken = default);
    Task<IngestAcceptedResponse> QueueIngestionAsync(IngestDocumentRequest request, CancellationToken cancellationToken = default);
    Task<AskQuestionResponse> AskAsync(AskQuestionRequest request, CancellationToken cancellationToken = default);
    Task<DuplicateCheckResponse> FindDuplicatesAsync(DuplicateCheckRequest request, CancellationToken cancellationToken = default);
    IReadOnlyList<KnowledgeDocument> ListDocuments();
}
