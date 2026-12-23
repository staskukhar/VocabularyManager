# Proposal

## Why

Vocabulary learners retain words better with visual cues, but the app currently offers only text
(definition, CEFR level, example sentences) per meaning. Adding an optional AI-generated image to
each meaning provides a visual anchor that aids recall without requiring users to source images manually.

## What Changes

- Add optional `Image` (`byte[]`) column to the `Meaning` entity, stored as PostgreSQL `bytea`.
- Add a "Generate image with AI" checkbox to `MeaningForm` — visible only when the meaning has no image yet.
- Introduce an async enrichment path mirroring the existing example-enrichment flow: a new
  `EnrichMeaningWithImageMessage` → `ImageEnrichmentConsumer` → DALL-E 2 (256×256) → `Meaning.Image`.
- Extend `IEnrichmentPublisher` with an overload for the new message type.
- Inject `IEnrichmentPublisher` into `WordStorageManager` so new meanings added via word-update also
  trigger image generation when requested.
- Display the generated image as a small thumbnail (≈128 px) with an adjacent AI badge in the word
  detail view; show nothing extra when no image is present.
- Embed the image as an inline data-URI `<img>` in Anki export back-of-card HTML when present.

## Capabilities

### New Capabilities

- `meaning-image-enrichment`: AI-generated image attachment per meaning — creation trigger, async
  generation via DALL-E 2, `bytea` persistence, thumbnail display with AI badge, and Anki export inclusion.

### Modified Capabilities

## Impact

- **Core** — `Meaning` entity: new nullable `Image byte[]` property.
- **UseCases** — `MeaningDTO`, `AddMeaningRequest`, `UpdateMeaningRequest` gain `GenerateImage` /
  `Image` fields; new `IImageEnrichmentService` interface and `EnrichMeaningWithImageMessage` record;
  `IEnrichmentPublisher` extended; `WordStorageManager` gains `IEnrichmentPublisher` dependency;
  `VocabularyStorageManager` publishes image messages alongside existing enrichment messages.
- **Infrastructure** — `MeaningConfiguration` updated (nullable `bytea` column); new EF Core
  migration; new `AzureImageGenerationService` (DALL-E 2 via Semantic Kernel); `EnrichmentPublisher`
  updated; new `ImageEnrichmentConsumer`; `EnrichmentBackgroundService` subscribes to new message.
- **Api** — `MeaningMapper` and `WordMapper` carry `Image` bytes through.
- **BlazorApp** — `MeaningView` gains `Image byte[]?` and `GenerateImageWithAi bool` (UI-only);
  `MeaningForm.razor` shows checkbox when `Image == null`; `Word.razor` renders thumbnail + AI badge.
- **Database** — one EF Core migration adding a nullable `bytea` column to `Meanings`.
- **External** — Azure OpenAI (Images API / DALL-E 2); no new infrastructure services required.
