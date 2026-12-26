using RagAssistant.Application.DTOs;
using RagAssistant.Application.Services;
using RagAssistant.Domain.ValueObjects;
using RagAssistant.Infrastructure.AI;
using RagAssistant.Infrastructure.Queue;
using RagAssistant.Infrastructure.VectorStore;
using Xunit;

namespace RagAssistant.UnitTests;

public sealed class RagPipelineTests
{
    private static RagService CreateRag()
    {
        return new RagService(
            new SlidingWindowTextChunker(),
            new LocalHashedEmbeddingProvider(),
            new LocalGroundedSynthesizer(),
            new InMemoryVectorStore(),
            new ChannelIngestionQueue());
    }

    [Fact]
    public void SlidingWindowChunker_SplitsLongContentWithOverlap()
    {
        var chunker = new SlidingWindowTextChunker();
        var text = string.Join(' ', Enumerable.Repeat("scalable dotnet architecture", 40));

        var chunks = chunker.Chunk(text, maxChars: 120, overlapChars: 30);

        Assert.True(chunks.Count > 2);
        Assert.All(chunks, c => Assert.InRange(c.Length, 1, 120));
    }

    [Fact]
    public void CosineSimilarity_IdenticalVectorsReturnOne()
    {
        float[] v = [0.6f, 0.8f];
        var score = VectorMath.CosineSimilarity(v, v);
        Assert.InRange(score, 0.999f, 1.001f);
    }

    [Fact]
    public async Task AskAndDuplicateCheck_ReturnGroundedCitationsAndMatches()
    {
        var rag = CreateRag();
        await rag.IngestImmediateAsync(new IngestDocumentRequest(
            "JWT Scaling Note",
            "jwt.md",
            "Stateless JWT validation allows horizontal load balancing across multiple API replicas."));

        var ask = await rag.AskAsync(new AskQuestionRequest("How does JWT help load balancing?", TopK: 2));
        Assert.NotEmpty(ask.Citations);
        Assert.Contains("JWT Scaling Note", ask.Answer);

        var dup = await rag.FindDuplicatesAsync(new DuplicateCheckRequest(
            "Stateless JWT validation allows horizontal load balancing across multiple API replicas.",
            Threshold: 0.7f));
        Assert.True(dup.HasPotentialDuplicate);
        Assert.Single(dup.Matches);
    }

    [Fact]
    public async Task QueueIngestion_ReturnsAcceptedJob()
    {
        var rag = CreateRag();
        var accepted = await rag.QueueIngestionAsync(new IngestDocumentRequest("Async Doc", "async.md", "Queued work item."));
        Assert.Equal("Queued", accepted.Status);
        Assert.NotEqual(Guid.Empty, accepted.JobId);
    }
}
