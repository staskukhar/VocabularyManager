# Tasks

## 1. Core data model

- [ ] 1.1 Add `Example` entity to `src/VocabularyManager.Core/Entities/Example.cs` with properties `Id`, `Sentence` (non-empty string), `IsAiGenerated` (bool), `MeaningId` (int), and navigation `Meaning?`; verify the project builds with no errors.
- [ ] 1.2 Add `ExamplesByMeaningIdSpecification` to `src/VocabularyManager.Core/Specifications/` that filters `Example` by `MeaningId`; verify the spec can be instantiated and compiles.
- [ ] 1.3 Add `ExampleConfiguration : IEntityTypeConfiguration<Example>` to `src/VocabularyManager.Infrastructure/Data/Configurations/` using Fluent API: set `Sentence` max length 2000, configure the FK to `Meaning` with cascade delete; verify by inspecting the generated migration SQL.
- [ ] 1.4 Register `IRepositoryBase<Example>` as `GenericRepository<Example>` in `src/VocabularyManager.Infrastructure/DependencyInjection.cs`; verify by running `dotnet build`.
- [ ] 1.5 Add and apply the EF Core migration `AddExamplesTable` (`dotnet ef migrations add AddExamplesTable ...`; `dotnet ef database update ...`); verify the `Examples` table exists with the expected columns and FK constraint.

## 2. UseCases interfaces and DTO update

- [ ] 2.1 Add `IWordEnrichmentService` to `src/VocabularyManager.UseCases/Interfaces/` with method `Task<string> GenerateExampleAsync(string wordContent, string? lexemeType, string? level, CancellationToken ct)`; verify the project builds.
- [ ] 2.2 Add `IEnrichmentPublisher` to `src/VocabularyManager.UseCases/Interfaces/` with method `Task PublishAsync(EnrichMeaningMessage message, CancellationToken ct)`; note: `EnrichMeaningMessage` will be defined in `Infrastructure` — use a forward reference or a shared DTO. Preferred: define the message record in `UseCases/DTOs/EnrichMeaningMessage.cs` so both layers can reference it without a circular dependency; verify the project builds.
- [ ] 2.3 Add `bool EnrichWithAi { get; init; }` (default `false`) to `src/VocabularyManager.UseCases/DTOs/AddWordRequest.cs`; verify the project builds with no breaking changes to existing callers.
- [ ] 2.4 Update `VocabularyStorageManager.AddWords` in `src/VocabularyManager.UseCases/Services/StoreManagers/VocabularyStorageManager.cs` to inject `IEnrichmentPublisher` and, after all meanings are persisted and when `EnrichWithAi == true`, publish one `EnrichMeaningMessage` per meaning; verify by running unit tests and confirming the method still compiles when `IEnrichmentPublisher` is registered.

## 3. Infrastructure: NuGet packages and Docker setup

- [ ] 3.1 Add `EasyNetQ` NuGet package to `src/VocabularyManager.Infrastructure/`; add `rabbitmq:management` service to `docker-compose.yml` with AMQP port 5672 and management port 15672; add RabbitMQ credentials to `.env.example`; verify `docker-compose up rabbitmq` starts successfully and the management UI is reachable.
- [ ] 3.2 Add `Microsoft.SemanticKernel` and `Microsoft.SemanticKernel.Connectors.AzureOpenAI` NuGet packages to `src/VocabularyManager.Infrastructure/`; verify `dotnet build` succeeds.

## 4. Infrastructure: messaging and AI services

- [ ] 4.1 Implement `EnrichmentPublisher : IEnrichmentPublisher` in `src/VocabularyManager.Infrastructure/Messaging/` using `IBus.PublishAsync<EnrichMeaningMessage>`; verify it implements the interface and compiles.
- [ ] 4.2 Implement `AzureWordEnrichmentService : IWordEnrichmentService` in `src/VocabularyManager.Infrastructure/AI/` using SK `IChatCompletionService` with a prompt that generates one example sentence given `wordContent`, `lexemeType`, and `level`; verify the class compiles and the prompt is non-empty.
- [ ] 4.3 Implement `EnrichmentConsumer` in `src/VocabularyManager.Infrastructure/Messaging/`: receives `EnrichMeaningMessage`, calls `IWordEnrichmentService.GenerateExampleAsync`, checks whether the meaning still exists, and if so persists one `Example` with `IsAiGenerated = true` via `IRepositoryBase<Example>`; verify the class compiles and handles the missing-meaning case silently.
- [ ] 4.4 Implement `EnrichmentBackgroundService : BackgroundService` in `src/VocabularyManager.Infrastructure/` that calls `IBus.SubscribeAsync<EnrichMeaningMessage>` on startup and holds the subscription alive until the cancellation token fires; verify it compiles and the subscription is set up in `ExecuteAsync`.
- [ ] 4.5 Register `IBus` (EasyNetQ `RabbitHutch.CreateBus`), `IEnrichmentPublisher`, `IWordEnrichmentService`, SK `Kernel`, and `EnrichmentConsumer` in `src/VocabularyManager.Infrastructure/DependencyInjection.cs`; add Azure OpenAI endpoint, API key, and deployment name to `appsettings.Development.json` (not committed — document required keys in `.env.example`); verify `dotnet build` succeeds.

## 5. API layer

- [ ] 5.1 Add `ExamplesController` to `src/VocabularyManager.Api/Controllers/` with two endpoints: `GET /api/examples?meaningId={id}` (returns `IEnumerable<ExampleDto>`, open to all authenticated users) and `DELETE /api/examples/{id}` (requires `Administrator` role); add `ExampleDto { Id, Sentence, IsAiGenerated, MeaningId }` response type; verify both endpoints return `200` and `403`/`404` as specified in the spec.
- [ ] 5.2 Register `EnrichmentBackgroundService` via `builder.Services.AddHostedService<EnrichmentBackgroundService>()` in `src/VocabularyManager.Api/Program.cs`; verify the API starts without errors (`dotnet run --project src/VocabularyManager.Api`).

## 6. BlazorApp

- [ ] 6.1 Add `ExampleView` model to `src/VocabularyManager.BlazorApp/Models/Views/ExampleView.cs` with `Id`, `Sentence`, `IsAiGenerated`, `MeaningId`; verify the project builds.
- [ ] 6.2 Add `List<ExampleView> Examples { get; set; }` to `src/VocabularyManager.BlazorApp/Models/Views/MeaningView.cs`; update any mapper or factory that constructs `MeaningView` to populate `Examples` from the API response; verify the project builds.
- [ ] 6.3 Add `bool EnrichWithAi` (default `false`) to the BlazorApp word-add request model and pass it through to `POST /api/Words` via `HttpService`; verify the field is serialized in the request body.
- [ ] 6.4 Add an unchecked `EnrichWithAi` checkbox to the word-add form component; verify the checkbox is rendered, defaults to unchecked, and its value is included in the submit payload.
- [ ] 6.5 Update the word detail / meaning list component to render examples beneath each meaning: show the sentence text, and for `IsAiGenerated == true` add an "AI" badge; omit the example section when `Examples` is empty; verify rendering manually with both AI and non-AI examples.

## 7. Integration verification

- [ ] 7.1 Run `dotnet build VocabularyManager.sln` and verify zero errors and zero warnings introduced by this change.
- [ ] 7.2 Start the full stack with `docker-compose up --build`; add a word via the BlazorApp with the `EnrichWithAi` checkbox checked; wait for enrichment to complete; verify the word detail page shows an example sentence with the "AI" badge.
- [ ] 7.3 Call `DELETE /api/examples/{id}` as an Administrator for the generated example; verify the example is removed and no longer shown in the word detail page.
- [ ] 7.4 Confirm that adding a word without the checkbox produces no enrichment messages in the RabbitMQ management UI (no queued or delivered messages for that word's meanings).

## Workflow follow-up

- Archive the change once all integration checks pass and the team has reviewed the planning artifacts.
