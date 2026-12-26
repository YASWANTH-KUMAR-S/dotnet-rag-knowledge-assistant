# RAG Knowledge Assistant (.NET 8)

Clean Architecture **ASP.NET Core 8** service demonstrating **Retrieval-Augmented Generation (RAG)**, **duplicate content detection**, **asynchronous background queue ingestion**, and **load-balanced stateless scaling** — with a **zero-cost local embedding & synthesis mode** requiring zero paid API keys.

## Architecture

```mermaid
flowchart LR
    Client["Client / Swagger"] --> LB["NGINX Load Balancer (least_conn)"]
    LB --> R1["RagApi Replica 1"]
    LB --> R2["RagApi Replica 2"]
    R1 & R2 --> Q["IIngestionQueue (Channel / Azure Queue ready)"]
    Q --> W["IngestionBackgroundWorker"]
    W --> C["SlidingWindowTextChunker"]
    C --> E["IEmbeddingProvider (Local Hashed / OpenAI ready)"]
    E --> V["IVectorStore (InMemory / MongoDB Atlas Vector ready)"]
    R1 & R2 --> S["IAnswerSynthesizer (Grounded Citations / OpenAI ready)"]
```

## Key Features
- **SOLID & OOP Strategy Interfaces:** `ITextChunker`, `IEmbeddingProvider`, `IAnswerSynthesizer`, `IVectorStore`, and `IIngestionQueue`.
- **Zero-Cost Default Mode:** Deterministic L2-normalized feature-hashing embeddings + grounded citation synthesis run locally with zero external costs.
- **Duplicate Content Detection:** `POST /api/v1/knowledge/duplicates` scores incoming content using cosine similarity thresholds.
- **Non-Blocking Event Ingestion:** `POST /api/v1/knowledge/ingest/async` immediately returns `202 Accepted` while `IngestionBackgroundWorker` chunks and embeds in the background.
- **Scalability & Load Balancing:** Rate limiting, `/health/live` & `/health/ready`, `docker-compose.yml` (2 replicas + NGINX), and `render.yaml` free tier blueprint.

## Run Locally
```bash
dotnet restore RagAssistant.sln
dotnet test RagAssistant.sln
dotnet run --project src/RagAssistant.Api
```

## Zero-Cost Deployment
- **Live Playground (GitHub Pages):** Automatically published by `.github/workflows/pages.yml` (100% free).
- **Live API Blueprint (Render Free Tier):** Ready via `render.yaml`.
- **CI:** `.github/workflows/ci.yml` restores, builds, and runs xUnit tests on every push.
