# Tasks

## 1. Domain & Persistence

- [x] 1.1 Add nullable `Image byte[]?` property to `Meaning` entity
  (`src/VocabularyManager.Core/Entities/Meaning.cs`) and verify the project builds without errors.

- [x] 1.2 Add a nullable `bytea` column mapping for `Image` in `MeaningConfiguration`
  (`src/VocabularyManager.Infrastructure/Data/Configurations/MeaningConfiguration.cs`) with no max
  length, then verify `dotnet build` succeeds.

- [x] 1.3 Add EF Core migration `AddMeaningImageColumn` via
  `dotnet ef migrations add AddMeaningImageColumn --project src/VocabularyManager.Infrastructure --startup-project src/VocabularyManager.Api`
  and verify the generated migration file contains an `AddColumn` for `Image` on `Meanings`.

- [ ] 1.4 Apply the migration with
  `dotnet ef database update --project src/VocabularyManager.Infrastructure --startup-project src/VocabularyManager.Api`
  and verify the `Meanings` table has an `Image` column of type `bytea`.

## 2. UseCases Contracts

- [x] 2.1 Add `byte[]? Image` to `MeaningDTO`
  (`src/VocabularyManager.UseCases/DTOs/MeaningDTO.cs`) and verify build.

- [x] 2.2 Add `bool GenerateImage` (default `false`) to `AddMeaningRequest`
  (`src/VocabularyManager.UseCases/DTOs/AddMeaningRequest.cs`) and verify build.

- [x] 2.3 Add `bool GenerateImage` (default `false`) and `byte[]? Image` to `UpdateMeaningRequest`
  (`src/VocabularyManager.UseCases/DTOs/UpdateMeaningRequest.cs`) and verify build.

- [x] 2.4 Create `EnrichMeaningWithImageMessage` record
  (`src/VocabularyManager.UseCases/DTOs/EnrichMeaningWithImageMessage.cs`) with properties
  `MeaningId int`, `WordContent string`, `LexemeType string?`, `Definition string?` and verify build.

- [x] 2.5 Create `IImageEnrichmentService` interface
  (`src/VocabularyManager.UseCases/Interfaces/IImageEnrichmentService.cs`) with method
  `Task<byte[]> GenerateImageAsync(string wordContent, string? lexemeType, string? definition, CancellationToken ct)`
  and verify build.

- [x] 2.6 Add `Task PublishAsync(EnrichMeaningWithImageMessage message, CancellationToken ct)`
  to `IEnrichmentPublisher`
  (`src/VocabularyManager.UseCases/Interfaces/IEnrichmentPublisher.cs`) and verify build.

## 3. Infrastructure — AI Image Service

- [x] 3.1 Create `AzureImageGenerationService`
  (`src/VocabularyManager.Infrastructure/AI/AzureImageGenerationService.cs`) implementing
  `IImageEnrichmentService`. Use the OpenAI .NET SDK (`OpenAIClient` configured with the Azure
  base URL `https://<resource>.openai.azure.com/openai/v1/`) to call the `gpt-image-2` model via
  `client.GetImageClient("gpt-image-2").GenerateImageAsync(prompt, options)`. Set `size` to
  `1024x1024` (smallest supported square) and `quality` to `low` (fastest / smallest output).
  The response returns `b64_json`; decode it to `byte[]` and return. Use the prompt template from
  design.md D7. Semantic Kernel's image service targets the legacy DALL-E path and should NOT be
  used here. Verify build.

- [x] 3.2 Register `IImageEnrichmentService` → `AzureImageGenerationService` in
  `DependencyInjection.cs` and verify the API starts without DI errors.

## 4. Infrastructure — Enrichment Pipeline

- [x] 4.1 Implement the new `PublishAsync(EnrichMeaningWithImageMessage, ...)` overload in
  `EnrichmentPublisher`
  (`src/VocabularyManager.Infrastructure/Messaging/EnrichmentPublisher.cs`) and verify build.

- [x] 4.2 Create `ImageEnrichmentConsumer`
  (`src/VocabularyManager.Infrastructure/Messaging/ImageEnrichmentConsumer.cs`). The `HandleAsync`
  method SHALL: load the `Meaning` by id, call `IImageEnrichmentService.GenerateImageAsync`, set
  `Meaning.Image`, save via repository. Verify build.

- [x] 4.3 Register `ImageEnrichmentConsumer` in DI
  (`src/VocabularyManager.Infrastructure/DependencyInjection.cs`) and verify build.

- [x] 4.4 Add a subscription for `EnrichMeaningWithImageMessage` in `EnrichmentBackgroundService`
  (`src/VocabularyManager.Infrastructure/EnrichmentBackgroundService.cs`), mirroring the existing
  `EnrichMeaningMessage` subscription. Verify build and that the service starts without errors.

## 5. Storage Managers

- [x] 5.1 In `VocabularyStorageManager.AddWords()`
  (`src/VocabularyManager.UseCases/Services/StorageManagers/VocabularyStorageManager.cs`), after
  publishing `EnrichMeaningMessage` entries, also publish `EnrichMeaningWithImageMessage` for each
  newly saved meaning whose corresponding `AddMeaningRequest.GenerateImage` is `true`. Verify build.

- [x] 5.2 Inject `IEnrichmentPublisher` into `WordStorageManager`
  (`src/VocabularyManager.UseCases/Services/StorageManagers/WordStorageManager.cs`). In
  `UpdateWord()`, identify meanings with `Id == 0` before `SaveChangesAsync`, then after saving
  publish `EnrichMeaningWithImageMessage` for those whose `UpdateMeaningRequest.GenerateImage` is
  `true`. Adjust `IWordStorageManager` interface if needed. Verify build.

## 6. API Layer

- [x] 6.1 Update `MeaningMapper.ToEntity(AddMeaningRequest)` and
  `MeaningMapper.ToEntity(UpdateMeaningRequest)` to carry the `Image` bytes onto the `Meaning`
  entity when present
  (`src/VocabularyManager.Api/Mappers/MeaningMapper.cs`). Verify build.

- [ ] 6.2 Verify that `GET /api/words/{id}` response JSON includes `image` (base64 string or null)
  for each meaning by running the API locally and inspecting the response for a word that has a
  meaning with a generated image.

## 7. Blazor — UI

- [x] 7.1 Add `byte[]? Image` and `bool GenerateImageWithAi` (default `false`) to `MeaningView`
  (`src/VocabularyManager.BlazorApp/Models/Views/MeaningView.cs`). Verify build.

- [x] 7.2 Add a "Generate image with AI" checkbox to `MeaningForm.razor`
  (`src/VocabularyManager.BlazorApp/Pages/MeaningForm.razor`) bound to `Meaning.GenerateImageWithAi`,
  visible only when `Meaning.Image == null`. Verify the checkbox appears on a new meaning and is
  absent on a meaning that already has an image.

- [x] 7.3 In `Word.razor`
  (`src/VocabularyManager.BlazorApp/Pages/Word.razor`), render a thumbnail `<img>` (≈128 px wide)
  and a `<FluentBadge>AI</FluentBadge>` beside it inside each meaning section when `meaning.Image`
  is not null. Use `data:image/png;base64,{Convert.ToBase64String(meaning.Image)}` as the `src`.
  Verify by opening a word with an AI image in the browser and confirming the thumbnail and badge appear.

- [x] 7.4 Verify the word detail page renders correctly for meanings both with and without images
  (no broken elements when `Image` is null).

## 8. Anki Export

- [x] 8.1 Update `AnkiExportService.RenderMeaning()`
  (`src/VocabularyManager.UseCases/Services/AnkiExportService.cs`) to prepend
  `<img src="data:image/png;base64,{Convert.ToBase64String(m.Image)}">` to the meaning HTML when
  `m.Image` is not null. Verify by exporting a vocabulary containing a meaning with an image and
  confirming the exported file contains a `data:image/png;base64` `<img>` tag.

## 9. Integration Verification

- [ ] 9.1 End-to-end test: create a word with one meaning with "Generate image with AI" checked;
  wait for async enrichment; reload the word; confirm the thumbnail and AI badge appear in the UI.

- [ ] 9.2 Verify the Anki export of that vocabulary contains an inline image in the back field.

- [ ] 9.3 Verify that adding a meaning (with the checkbox) to an existing word via the word detail
  edit flow also triggers image generation and displays the result after reload.

- [x] 9.4 Run `dotnet test` and confirm all existing tests pass without modification.

## Workflow follow-up

- Archive the change after all tasks are verified and the team has reviewed the planning artifacts.
