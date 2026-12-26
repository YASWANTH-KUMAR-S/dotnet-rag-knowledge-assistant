using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using RagAssistant.Application.Abstractions;
using RagAssistant.Application.DTOs;

namespace RagAssistant.Infrastructure.AI;

/// <summary>
/// Zero-cost deterministic local embedding provider using signed feature hashing.
/// Allows the full RAG and duplicate-detection pipeline to run with no paid API key.
/// </summary>
public sealed partial class LocalHashedEmbeddingProvider : IEmbeddingProvider
{
    private const int Dimensions = 256;
    public string ProviderName => "local-hashed-embeddings (zero-cost)";

    public Task<float[]> EmbedAsync(string text, CancellationToken cancellationToken = default)
    {
        var vector = new float[Dimensions];
        if (string.IsNullOrWhiteSpace(text))
            return Task.FromResult(vector);

        var tokens = TokenRegex().Matches(text.ToLowerInvariant());
        foreach (Match match in tokens)
        {
            var token = match.Value;
            if (token.Length < 2)
                continue;

            var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
            var index = BitConverter.ToUInt16(hashBytes, 0) % Dimensions;
            var sign = (hashBytes[2] & 1) == 0 ? 1f : -1f;
            vector[index] += sign;
        }

        // L2 normalize for cosine similarity stability.
        double sumSq = 0;
        for (var i = 0; i < Dimensions; i++)
            sumSq += vector[i] * vector[i];

        if (sumSq > 0)
        {
            var norm = (float)Math.Sqrt(sumSq);
            for (var i = 0; i < Dimensions; i++)
                vector[i] /= norm;
        }

        return Task.FromResult(vector);
    }

    [GeneratedRegex("[a-z0-9]+", RegexOptions.Compiled)]
    private static partial Regex TokenRegex();
}

/// <summary>
/// Zero-cost grounded synthesizer producing citation-backed answers without external LLM charges.
/// Swap with an OpenAI/Azure OpenAI implementation via DI when an API key is configured.
/// </summary>
public sealed class LocalGroundedSynthesizer : IAnswerSynthesizer
{
    public string ProviderName => "local-grounded-synthesizer (zero-cost)";

    public Task<string> SynthesizeAsync(string question, IReadOnlyList<Citation> citations, CancellationToken cancellationToken = default)
    {
        if (citations.Count == 0 || citations.All(c => c.Score <= 0.01f))
            return Task.FromResult("No strongly matching knowledge snippets were found for your question. Try ingesting relevant documentation first.");

        var top = citations.Take(2).ToList();
        var sb = new StringBuilder();
        sb.Append($"Based on the top {top.Count} retrieved knowledge source(s) for \"{question}\": ");
        for (var i = 0; i < top.Count; i++)
        {
            sb.Append($"[{i + 1}] ({top[i].Title}, score {top[i].Score:0.00}): {top[i].Snippet} ");
        }
        return Task.FromResult(sb.ToString().Trim());
    }
}
