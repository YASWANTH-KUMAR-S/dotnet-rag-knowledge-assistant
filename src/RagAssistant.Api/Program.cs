using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using RagAssistant.Application.Abstractions;
using RagAssistant.Application.DTOs;
using RagAssistant.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title = "RAG Knowledge Assistant API",
        Version = "v1",
        Description = "Clean Architecture .NET 8 RAG pipeline with duplicate detection, async background ingestion queue, and zero-cost local embedding/synthesis mode."
    });
});

builder.Services.AddRagAssistantInfrastructure();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("rag", limiter =>
    {
        limiter.PermitLimit = 45;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueLimit = 5;
    });
});

builder.Services.AddHealthChecks()
    .AddCheck("self", () => HealthCheckResult.Healthy("RAG API replica healthy"), tags: ["live", "ready"]);

builder.Services.AddCors(options => options.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

// Seed synthetic knowledge base documents on startup so Swagger works immediately with zero cost.
using (var scope = app.Services.CreateScope())
{
    var rag = scope.ServiceProvider.GetRequiredService<IRagService>();
    await rag.IngestImmediateAsync(new IngestDocumentRequest(
        "Multi-JWT Authentication Guide",
        "docs/auth.md",
        "Stateless Multi-JWT authentication inspects the issuer claim and routes validation to the matching tenant signing scheme. Avoid sticky sessions behind load balancers by keeping signing keys synchronized via environment secrets."));
    await rag.IngestImmediateAsync(new IngestDocumentRequest(
        "Async Background Ingestion Pattern",
        "docs/queues.md",
        "Heavy document import and embedding jobs should never block HTTP threads. Enqueue work onto a bounded channel locally or Azure Storage Queues and Service Bus in production, returning HTTP 202 Accepted immediately."));
    await rag.IngestImmediateAsync(new IngestDocumentRequest(
        "Duplicate Content Detection with Cosine Similarity",
        "docs/dedup.md",
        "Documents are split with overlapping sliding-window chunking, converted to L2-normalized embedding vectors, and compared with cosine similarity. Scores above 0.65 flag potential duplicates before publishing."));
}

app.UseCors();
app.UseRateLimiter();
app.UseSwagger();
app.UseSwaggerUI();

app.Use(async (context, next) =>
{
    context.Response.Headers["X-Served-By"] = Environment.MachineName;
    await next();
});

app.MapGet("/", () => Results.Ok(new
{
    service = "RAG Knowledge Assistant API",
    mode = "zero-cost local embeddings & grounded synthesis",
    replica = Environment.MachineName,
    docs = "/swagger"
}));

app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = r => r.Tags.Contains("live") });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = r => r.Tags.Contains("ready") });

app.MapControllers().RequireRateLimiting("rag");
app.Run();
