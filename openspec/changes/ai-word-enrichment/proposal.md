# Proposal

## Why

Words imported from the Oxford Dictionary arrive with CEFR level and part-of-speech metadata but `Definition = null` and no example sentences, making those entries nearly unusable for study or Anki export. AI-generated definitions and contextual example sentences fill that gap without requiring manual data entry for every word.

## What Changes

- Add an `Example` entity (`Id`, `Sentence`, `IsAiGenerated`, `MeaningId`) with a FK to `Meaning`, owned in its own table.
- Add a `bool EnrichWithAi` flag (default `false`) to the `AddWordRequest` DTO; when set, the API queues an enrichment job for each meaning after the word is saved.
- Introduce an asynchronous enrichment pipeline: RabbitMQ queue (via EasyNetQ), Azure OpenAI + Semantic Kernel for generation, and a `BackgroundService` consumer hosted in the API process.
- When `EnrichWithAi` is set and the word is added without meanings, generate its meanings (part of speech, definition, CEFR level), each with one example sentence. The maximum number of meanings is configurable and defaults to 3.
- Expose CRUD endpoints for `Example` resources (`GET` by meaning, `DELETE` by id); creation is handled exclusively by the enrichment pipeline.
- Update the BlazorApp to show examples per meaning with an "AI" badge on `IsAiGenerated` entries, and add an `EnrichWithAi` checkbox (unchecked by default) to the word-add form.

## Capabilities

### New Capabilities

- `word-enrichment`: AI-driven generation of meanings for words that have none, and generation and management of example sentences for word meanings, including the `Example` entity, the async RabbitMQ/EasyNetQ + Azure OpenAI pipeline, and the enrichment-aware word-add flow.

### Modified Capabilities

## Impact

- **Core**: new `Example` entity; new `ExamplesByMeaningId` specification.
- **Infrastructure**: new EF Core configuration + migration; `EnrichmentPublisher`, `EnrichmentConsumer`, `EnrichmentBackgroundService`; `AzureWordEnrichmentService` (Semantic Kernel + Azure OpenAI); updated `DependencyInjection`.
- **UseCases**: new `IWordEnrichmentService` and `IEnrichmentPublisher` interfaces; `AddWordRequest` gains `EnrichWithAi`; `VocabularyStorageManager.AddWords` calls the publisher when the flag is set.
- **Api**: new `ExamplesController` (`GET /api/examples?meaningId={id}`, `DELETE /api/examples/{id}`); `BackgroundService` registered at startup.
- **BlazorApp**: `MeaningView` gains `List<ExampleView>`; word-add UI gains the opt-in checkbox; word detail page renders examples with AI badge.
- **Dependencies**: `EasyNetQ`, `Microsoft.SemanticKernel`, `Microsoft.SemanticKernel.Connectors.AzureOpenAI` added to `Infrastructure`; `docker-compose.yml` gains a `rabbitmq:management` service.
- **Configuration**: Azure OpenAI endpoint and API key added to `appsettings`; `Enrichment:MaxMeaningsPerWord` (default 3) limits generated meanings and can be overridden through `docker-compose.yml` / `.env`.
