# Design

## Context

The API is a Clean Architecture ASP.NET Core app with five layers: `Core`, `UseCases`, `Infrastructure`, `Api`, `BlazorApp`. Repositories use Ardalis `Specification`. EF Core targets PostgreSQL 16. The existing `Meaning` entity has `LexemeType`, `Definition`, and `Level` fields but no attached examples. The word-add path (`POST /api/Words`) accepts `IEnumerable<AddWordRequest>` and delegates to `VocabularyStorageManager.AddWords`. See `proposal.md - Why` for the motivation.

## Goals / Non-Goals

**Goals:**
- Introduce the `Example` entity and its persistence layer.
- Add an asynchronous enrichment pipeline (RabbitMQ + EasyNetQ, Azure OpenAI + Semantic Kernel, `BackgroundService`).
- Keep the synchronous word-add response unaffected by AI latency.
- Keep example creation exclusive to the enrichment pipeline (no manual create endpoint).

**Non-Goals:**
- Styled Anki export (Feature 2 — separate change).
- DALL-E image generation (Feature 2).
- Manual example authoring via the UI.
- Retry UI / enrichment status polling endpoint (can be added later).
- Filling in missing definitions on meanings that already exist.

## Decisions

### 1. Separate `Examples` table with FK to `Meaning`

**Decision:** `Example` owns a `MeaningId` FK, not a `WordId` FK.

**Rationale:** A meaning already represents one specific sense of a word (lexeme type + CEFR level). An example sentence is evidence of that specific sense in use, not of the word in general. This mirrors standard lexicographic practice and avoids ambiguity when a word has multiple meanings.

**Alternative considered:** FK on `Word` — simpler but loses the sense-level link; a word with "bank (noun, finance)" and "bank (noun, geography)" would need separate examples anyway.

### 2. `BackgroundService` inside the API process (Option A)

**Decision:** Host the RabbitMQ consumer as a `BackgroundService` in the API project, not in a separate `VocabularyManager.Worker`.

**Rationale:** Avoids a sixth project and additional Docker service for a single job type. The interface boundary (`IWordEnrichmentService`, `IEnrichmentPublisher`) means extraction to a worker is straightforward later.

**Alternative considered:** Separate Worker project — cleaner at scale but premature; the extra infrastructure cost is not justified yet.

### 3. EasyNetQ over MassTransit

**Decision:** Use EasyNetQ for the RabbitMQ abstraction.

**Rationale:** EasyNetQ is a thin, opinionated wrapper that fits a single-queue, single-consumer pattern with minimal boilerplate. MassTransit would add significant ceremony for one message type.

**Alternative considered:** `System.Threading.Channels` (in-process) — no durability; jobs lost on restart. RabbitMQ was already chosen for durability and future extensibility.

### 4. Semantic Kernel with Azure OpenAI backend

**Decision:** Use `Microsoft.SemanticKernel` + `Microsoft.SemanticKernel.Connectors.AzureOpenAI` for the generation call.

**Rationale:** SK abstracts the model provider behind `IChatCompletionService`; swapping to a different Azure deployment or another provider requires only a registration change in `DependencyInjection`, not a service rewrite.

**Alternative considered:** Direct `HttpClient` to Azure OpenAI REST API — lower-level, loses the abstraction benefit and prompt template support.

### 5. Message carries data, not just an ID

**Decision:** `EnrichMeaningMessage` carries `{ MeaningId, WordContent, LexemeType, Level }`.

**Rationale:** The consumer has everything it needs to build the prompt without a DB round-trip, reducing latency and DB load. The fields are small and stable.

**Alternative considered:** Message carries only `MeaningId`; consumer loads the meaning from the DB. Simpler message but adds a synchronous DB query in the hot enrichment path.

### 6. No manual Example creation endpoint

**Decision:** `ExamplesController` exposes only `GET /api/examples?meaningId={id}` and `DELETE /api/examples/{id}`. There is no `POST /api/examples`.

**Rationale:** Examples are always AI-generated in this change. A manual create endpoint can be added later if needed; omitting it prevents accidental misuse and keeps `IsAiGenerated` semantically trustworthy.

### 7. Separate message for meaning generation

**Decision:** A word added without meanings is published as `EnrichWordMessage { WordId, WordContent }`, which EasyNetQ routes to its own queue. The consumer skips words that are missing or already have meanings.

**Rationale:** `EnrichMeaningMessage` requires a `MeaningId`, which does not exist yet. Checking for existing meanings at consume time keeps redelivery and repeated adds from creating duplicates, so the publisher does not need to know the word's current state.

### 8. One model call returns meanings and examples

**Decision:** `GenerateMeaningsAsync` asks for structured JSON output holding every meaning together with its example, and the consumer saves them in a single `SaveChanges`.

**Rationale:** One call per word instead of one per meaning, and no partially enriched word if something fails. Model output is untrusted input, so it is validated before saving (see the spec).

**Alternative considered:** Generate meanings first, then publish an `EnrichMeaningMessage` for each. Reuses the example path but costs more calls and can leave meanings without examples.

## Layer mapping

```
Core/Entities/
  Example                           ← Id, Sentence, IsAiGenerated, MeaningId, Meaning?

Core/Specifications/
  ExamplesByMeaningIdSpecification  ← filters Examples by MeaningId

UseCases/Interfaces/
  IWordEnrichmentService            ← Task<string> GenerateExampleAsync(wordContent, lexemeType, level)
                                      Task<IReadOnlyList<GeneratedMeaning>> GenerateMeaningsAsync(wordContent, maxMeanings)
  IEnrichmentPublisher              ← Task PublishAsync(EnrichMeaningMessage | EnrichWordMessage)

Infrastructure/Messaging/
  EnrichMeaningMessage              ← record { MeaningId, WordContent, LexemeType?, Level? }
  EnrichmentPublisher               ← IBus.PublishAsync, implements IEnrichmentPublisher
  EnrichmentConsumer                ← handles EnrichMeaningMessage, calls service, saves Example

Infrastructure/AI/
  AzureWordEnrichmentService        ← SK IChatCompletionService, implements IWordEnrichmentService

Infrastructure/
  EnrichmentBackgroundService       ← BackgroundService, registers IBus.SubscribeAsync on startup
  DependencyInjection               ← registers IBus (EasyNetQ), SK Kernel, all new services

Api/
  ExamplesController                ← GET /api/examples?meaningId={id}, DELETE /api/examples/{id}
  BackgroundService host            ← registered via AddHostedService<EnrichmentBackgroundService>

UseCases/DTOs/
  AddWordRequest                    ← gains bool EnrichWithAi (default false)

UseCases/Services/StoreManagers/
  VocabularyStorageManager          ← calls IEnrichmentPublisher per meaning when flag is set,
                                      or once per word when the request has no meanings
  EnrichWordMessage                 ← record { WordId, WordContent }
  GeneratedMeaning                  ← record { LexemeType, Definition, Level, Example }
```

## Risks / Trade-offs

- **RabbitMQ unavailability at startup** → The `BackgroundService` should catch connection exceptions and retry with backoff; EasyNetQ has built-in reconnect. If RabbitMQ is down, words can still be saved (enrichment is fire-and-forget), but messages will be lost. Mitigation: use EasyNetQ's durable queues and persistent messages.
- **Azure OpenAI rate limits / quota** → Enrichment for a large batch import could hit rate limits. Mitigation: EasyNetQ consumer processes one message at a time by default; throttling is implicitly handled. Add retry on `429` responses via SK retry policy if needed.
- **Stale messages** → If a meaning is deleted before its enrichment message is consumed, the consumer will fail to find the meaning. Mitigation: consumer checks for meaning existence before persisting; silently discards the message if not found.
- **Model prompt quality** → Prompt engineering is not specced; the initial prompt is an implementation detail. If quality is poor, the prompt can be tuned without schema changes.

## Migration Plan

1. Add and run EF Core migration (`AddExamplesTable`) — additive, no data loss.
2. Deploy updated API (new `BackgroundService` connects to RabbitMQ on startup).
3. Add `rabbitmq` service to `docker-compose.yml`; update `.env.example` with RabbitMQ credentials.
4. Add Azure OpenAI config to `appsettings.Development.json` (not committed) and to production secrets.

Rollback: remove the migration (`dotnet ef migrations remove`), revert the API deployment. RabbitMQ queue can be left running; unprocessed messages expire naturally.

## Configuration

The Azure OpenAI deployment name and model are stored as configurable placeholders in `appsettings.json` (e.g. under `AzureOpenAI:DeploymentName`). No default value is committed; the deployment name is required at runtime and the application should fail fast on startup if it is absent.

`Enrichment:MaxMeaningsPerWord` sets the maximum number of generated meanings. It defaults to 3, can be overridden with `ENRICHMENT_MAX_MEANINGS_PER_WORD` through `docker-compose.yml`, and the application should fail fast on startup if the value is not a positive integer.

## Resolved Decisions

- **Examples per meaning:** A meaning can hold multiple `Example` records (the schema imposes no uniqueness constraint on `MeaningId`). However, each enrichment message generates exactly one example. Triggering enrichment twice on the same meaning produces two examples; this is acceptable and left to the user to manage via deletion.
