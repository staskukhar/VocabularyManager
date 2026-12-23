# Design

## Context

The app already has an async AI enrichment pipeline: `IEnrichmentPublisher` publishes messages via
RabbitMQ (EasyNetQ), `EnrichmentBackgroundService` subscribes and dispatches to consumer classes,
and consumers call `IWordEnrichmentService` (Azure OpenAI via Semantic Kernel) to generate examples.
See proposal.md for motivation.

**Current `Meaning` entity** has `Id`, `LexemeType`, `Definition`, `Level`, `WordId`, `Examples`.
No image storage exists.

**Two save paths create meanings** that need to trigger image generation:
1. `POST /api/words` → `VocabularyStorageManager.AddWords()` — already has `IEnrichmentPublisher`.
2. `PUT /api/words` → `WordStorageManager.UpdateWord()` — does **not** currently have `IEnrichmentPublisher`.

## Goals / Non-Goals

**Goals:**
- Store a generated image as `byte[]` on `Meaning` (PostgreSQL `bytea`)
- Trigger generation asynchronously on the same RabbitMQ bus as existing enrichment
- Surface a checkbox in `MeaningForm` only when no image yet exists
- Render a thumbnail + AI badge in the word detail view
- Include the image inline in Anki export

**Non-Goals:**
- Manual image upload by users
- Re-generation of an existing image
- Azure Blob Storage or any external file store
- Image moderation or content filtering
- Serving images via a dedicated endpoint (Blazor reads them from the word JSON)

## Decisions

### D1: Store as `byte[]` → PostgreSQL `bytea`, not base64 `text`

`bytea` is ~25 % smaller on disk than a base64 `text` column and EF Core maps `byte[]` natively.
`System.Text.Json` serializes `byte[]` as base64 automatically, so the API response already delivers
the data in the format Blazor needs for the `<img>` data-URI. No manual encode/decode anywhere.

**Alternative considered:** `text` column with base64 string — works but wastes space and forces
manual conversion in mappers.

### D2: `gpt-image-2`, not DALL-E 2 or DALL-E 3

`gpt-image-2` is **Generally Available on Azure OpenAI** and is the current recommended generation
model. DALL-E 3 was **retired on Azure on March 4, 2026** and is no longer available.

**Confirmed size constraints** (from Azure docs):
- Both edges must be multiples of 16 px
- Long edge ≤ 3840 px; aspect ratio ≤ 3:1
- Total pixels 655,360–8,294,400
- Minimum practical square: **1024×1024** (~500 KB PNG; ~670 KB base64 in JSON)
- No sub-1K option exists (minimum pixel count rules it out)

**Response format:** always `b64_json` (no URL option) — aligns exactly with the `byte[]` storage approach; no extra decoding needed.

**Azure endpoint:** uses the new `/openai/v1/` path:
`POST https://<resource>.openai.azure.com/openai/v1/images/generations?api-version=preview`

**Semantic Kernel compatibility:** SK's existing `AzureOpenAIImageGenerationService` targets the
legacy DALL-E deployment path. For `gpt-image-2` use the OpenAI .NET SDK directly, configured with
the Azure base URL, which supports the `/v1/` endpoint natively.

**Alternatives considered:** DALL-E 2 — no longer available on Azure; DALL-E 3 — retired March 2026.

### D3: New `IImageEnrichmentService` interface, not extending `IWordEnrichmentService`

Image generation is a distinct concern (different API endpoint, different prompt, different output
type). A new interface keeps `IWordEnrichmentService` focused and allows different implementations
or configuration per concern.

### D4: New `EnrichMeaningWithImageMessage` record on the same bus

Reuses `EnrichmentBackgroundService` subscription infrastructure. A new message type and a new
consumer (`ImageEnrichmentConsumer`) follow the identical pattern of `EnrichMeaningMessage` /
`EnrichmentConsumer`. No new broker or queue infrastructure.

### D5: Inject `IEnrichmentPublisher` into `WordStorageManager`

`VocabularyStorageManager` already has this dependency for existing enrichment. `WordStorageManager`
handles the `PUT /api/words` path where new meanings (Id = 0) can appear; it needs the same
injection to publish image messages after `SaveChangesAsync` assigns IDs.

**Alternative considered:** Return new meaning IDs from `UpdateWord` and publish in the controller —
leaks enrichment concern into the API layer.

### D6: `GenerateImageWithAi` is a UI-only flag on `MeaningView`, not persisted

The flag is only needed for the duration of the create/update request. It flows from the checkbox
through `AddMeaningRequest.GenerateImage` / `UpdateMeaningRequest.GenerateImage` to the storage
manager, where it drives message publishing. It never touches the domain entity.

### D7: Prompt design for `gpt-image-2`

Prompt template: `"Simple vocabulary illustration for the word '{wordContent}' ({lexemeType}): {definition}. Clean, flat, educational style."`

Using the word content, lexeme type, and definition gives the model enough context for a
concept-accurate image.

## Risks / Trade-offs

| Risk | Mitigation |
|---|---|
| `bytea` values inflate the word JSON payload in Blazor | Minimum is 1024×1024 (~500 KB PNG, ~670 KB base64); acceptable for pages with 1–3 meanings. Use `quality: low` to reduce size further at the cost of some fidelity |
| `gpt-image-2` generation fails or times out | Consumer catches exceptions; `Meaning.Image` stays `null`; user sees no broken image |
| Azure OpenAI Images API not configured | Service throws at startup if connection settings absent; existing enrichment has the same risk — handled by `EnrichmentOptions` validation |
| `WordStorageManager.UpdateWord` does not distinguish new from updated meanings for enrichment | New meanings have `Id = 0` before `SaveChangesAsync`; after save EF assigns IDs — publish only for meanings whose `Id` was 0 before the save |

## Migration Plan

1. Add EF Core migration (`AddMeaningImageColumn`) adding a nullable `bytea` column `Image` to `Meanings`.
2. Run `dotnet ef database update` — no data migration needed; existing rows get `null`.
3. Deploy API and BlazorApp — no downtime; `Image` is nullable throughout.
4. Rollback: remove the migration and redeploy; no data is lost (column is new, additive).
