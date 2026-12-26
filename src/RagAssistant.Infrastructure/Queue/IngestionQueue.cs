using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RagAssistant.Application.Abstractions;
using RagAssistant.Application.DTOs;
using RagAssistant.Domain.Entities;

namespace RagAssistant.Infrastructure.Queue;

/// <summary>
/// Bounded channel-backed queue providing non-blocking ingestion similar to
/// Azure Storage Queues / Azure Service Bus in a zero-cost self-contained runtime.
/// </summary>
public sealed class ChannelIngestionQueue : IIngestionQueue
{
    private readonly Channel<IngestionJob> _channel = Channel.CreateBounded<IngestionJob>(
        new BoundedChannelOptions(200) { FullMode = BoundedChannelFullMode.Wait });

    public ValueTask EnqueueAsync(IngestionJob job, CancellationToken cancellationToken = default) =>
        _channel.Writer.WriteAsync(job, cancellationToken);

    public IAsyncEnumerable<IngestionJob> DequeueAllAsync(CancellationToken cancellationToken) =>
        _channel.Reader.ReadAllAsync(cancellationToken);
}

public sealed class IngestionBackgroundWorker(
    IIngestionQueue queue,
    IServiceScopeFactory scopeFactory,
    ILogger<IngestionBackgroundWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var job in queue.DequeueAllAsync(stoppingToken))
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var rag = scope.ServiceProvider.GetRequiredService<IRagService>();
                await rag.IngestImmediateAsync(new IngestDocumentRequest(job.Title, job.Source, job.Content), stoppingToken);
                logger.LogInformation("Processed ingestion job {JobId} ({Title})", job.JobId, job.Title);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Failed processing ingestion job {JobId}", job.JobId);
            }
        }
    }
}
