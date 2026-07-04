# Architecture Improvements

This document records the findings of a clean-architecture audit of the VocabularyManager solution and proposes concrete improvements. Items are ordered by priority.

---

## Current Layer Map

```
VocabularyManager.Core           — Domain (entities, specifications)
VocabularyManager.UseCases       — Application (interfaces, DTOs, services, validators)
VocabularyManager.Infrastructure — Infrastructure (EF Core, repositories, parsers)
VocabularyManager.Api            — Presentation — ASP.NET Core Web API
VocabularyManager.BlazorApp      — Presentation — Blazor WASM client
```

---

## 1. Common Layers vs. Per-Project Layers

**Decision: introduce one `Common` project; keep per-project types everywhere else.**

A `VocabularyManager.Common` class library will hold cross-cutting, zero-business-logic utilities (constants, helpers) that would otherwise be duplicated. Every other project owns its own types — no shared DTO/Contracts project.

### Why no shared Contracts project?

`BlazorApp` currently references `UseCases` only to consume five DTO types (`WordDTO`, `MeaningDTO`, `PlainListOfWordsResponseDTO`, `TopWordByDefinitionsDto`, `TopVocabularyByWordsDto`). That single reference transitively pulls `AngleSharp`, `FluentValidation`, and `Microsoft.Extensions.DependencyInjection.Abstractions` into the Blazor WASM bundle — dead weight the browser must download.

The correct fix is to give `BlazorApp` its own response models and remove the `UseCases` reference. A shared `Contracts` project is unnecessary because this is a single bounded context; per-project DTOs keep the client free to evolve independently of the server model.

### Target dependency graph

```
Common  ←  Core  ←  UseCases  ←  Infrastructure  ←  Api
       ←  BlazorApp
```

### `VocabularyManager.Common` — rules and seed content

- **No project references.** Minimal NuGet dependencies (BCL only).
- **No domain entities, DTOs, or service interfaces.** Those belong in their respective layers.
- **No framework packages** (`EF Core`, `ASP.NET Core`, etc.).
- If a class is only meaningful in one project, it stays there.

Seed content to migrate here:
- `BlazorApp/Constants/VocabularyConstants.cs`
- `BlazorApp/Models/Constants/FileExtensionsConstants.cs`
- `BlazorApp/Models/Constants/OtherConstants.cs`
- Any future string-helper, pagination, or formatting utilities.

---

## 2. Misplaced Units (Clean Architecture Violations)

### 2.1 `[Required]` and `[JsonIgnore]` on domain entities — HIGH

**Affected files:**
- `src/VocabularyManager.Core/Entities/Vocabulary.cs`
- `src/VocabularyManager.Core/Entities/Word.cs`
- `src/VocabularyManager.Core/Entities/Meaning.cs`

**Problem:** Domain entities use `[Required]` (`System.ComponentModel.DataAnnotations`) and `[JsonIgnore]` (`System.Text.Json.Serialization`). The domain layer must not know about validation frameworks or serialization formats.

- `[Required]` is redundant: EF Core schema constraints are already handled by the Fluent API in `Infrastructure/Data/Configurations/`. Validation rules belong in FluentValidation validators (`UseCases/Validators/`), not on the entity.
- `[JsonIgnore]` is a serialization concern that belongs in the presentation layer. Navigation-property cycles should be handled by the JSON serializer, not the domain model.

**Fix:**
1. Remove all `[Required]` and `[JsonIgnore]` annotations from the three entity files.
2. Configure cycle handling in `Api/Program.cs`:
   ```csharp
   builder.Services.AddControllers()
       .AddJsonOptions(o =>
           o.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles);
   ```

---

### 2.2 Oxford Dictionary parsers in `UseCases` — MEDIUM

**Affected files:**
- `src/VocabularyManager.UseCases/Services/Parsers/OxfordDictionaryParser.cs`
- `src/VocabularyManager.UseCases/Services/Parsers/SimpleOxfordDictionaryParser.cs`
- `src/VocabularyManager.UseCases/VocabularyManager.UseCases.csproj` (`AngleSharp` package)

**Problem:** Both parsers perform real HTTP and HTML I/O via `AngleSharp`. I/O is an infrastructure concern. The application layer should declare _what_ it needs (`IWordParser<T>`) and leave the actual I/O to Infrastructure.

**Fix:**
1. Move both parser classes to `src/VocabularyManager.Infrastructure/Parsers/`.
2. Remove `AngleSharp` from `UseCases.csproj`; keep (or add) it only in `Infrastructure.csproj`.
3. Update the DI registration in `Infrastructure/DependencyInjection.cs` to register `SimpleOxfordDictionaryParser`.
4. `IWordParser<T>` stays in `UseCases/Interfaces/` — no change needed there.

---

### 2.3 `DbContext` registration and `MigrateAsync()` in `Api/Program.cs` — MEDIUM

**Affected files:**
- `src/VocabularyManager.Api/Program.cs`
- `src/VocabularyManager.Infrastructure/DependencyInjection.cs`
- `src/VocabularyManager.Api/VocabularyManager.Api.csproj`

**Problem:** `Api/Program.cs` calls `options.UseNpgsql(...)` and `context.Database.MigrateAsync()` directly. The concrete database technology and migration strategy are infrastructure concerns; the API entry point should not know that PostgreSQL is used.

**Fix:**
1. Update `AddInfrastructure(IServiceCollection, IConfiguration)` to accept `IConfiguration` and move the `AddDbContext<VocabularyContext>` call (with `UseNpgsql`) and the startup migration into that method.
2. Call only `builder.Services.AddInfrastructure(builder.Configuration)` from `Program.cs`.
3. Remove explicit `Microsoft.EntityFrameworkCore` and `Npgsql.EntityFrameworkCore.PostgreSQL` package references from `Api.csproj` (they arrive transitively through `Infrastructure`).

---

### 2.4 `BlazorApp` → `UseCases` reference inflates WASM bundle — MEDIUM

**Affected files:**
- `src/VocabularyManager.BlazorApp/VocabularyManager.BlazorApp.csproj`
- `src/VocabularyManager.BlazorApp/Pages/Home.razor`
- `src/VocabularyManager.BlazorApp/Pages/VocabularyCreator.razor`
- `src/VocabularyManager.BlazorApp/Pages/Components/WordPreviewList.razor`
- `src/VocabularyManager.BlazorApp/Pages/Components/OxfordVocabularyLoader.razor` (dead `@using`)
- `src/VocabularyManager.BlazorApp/Pages/AboutVocabulary.razor` (dead `@using`)

**Problem:** Described in section 1.

**Fix:**
1. Add BlazorApp-owned response models under `src/VocabularyManager.BlazorApp/Models/`:
   - `DashboardTopWordItem.cs` (mirrors `TopWordByDefinitionsDto`)
   - `DashboardTopVocabularyItem.cs` (mirrors `TopVocabularyByWordsDto`)
   - `PlainWordsResponse.cs` (mirrors `PlainListOfWordsResponseDTO`)
   - Use existing `WordView` / `MeaningView` (in `Models/Views/`) as working models instead of `WordDTO`/`MeaningDTO`.
2. Update the four pages/components to use the new types; remove the dead `@using` statements.
3. Remove `<ProjectReference Include="...VocabularyManager.UseCases.csproj" />` from `BlazorApp.csproj`.

---

### 2.5 Controllers accept raw domain entities — MEDIUM

**Affected files:**
- `src/VocabularyManager.Api/Controllers/VocabulariesController.cs`
- `src/VocabularyManager.Api/Controllers/WordsController.cs`
- `src/VocabularyManager.Api/Controllers/MeaningsController.cs`
- `src/VocabularyManager.Api/Controllers/WordParserController.cs`

**Problem:** Write endpoints bind directly to domain entities (e.g. `[FromBody] Vocabulary`, `[FromBody] IEnumerable<Word>`). This couples the HTTP contract to the domain model — any internal rename or restructuring breaks the public API.

**Fix:**
1. Introduce request DTOs in `src/VocabularyManager.UseCases/DTOs/` for write operations (e.g. `CreateVocabularyRequest`, `AddWordRequest`).
2. Update controllers to accept request DTOs and let the service/storage-manager layer map them to domain entities.
3. Read endpoints that already return `WordDTO`/`MeaningDTO` are unaffected.

---

### 2.6 DI extension methods in `UseCases` couple it to a framework — LOW

**Affected files:**
- `src/VocabularyManager.UseCases/Services/DIExtensions/ServicesInjectingExtensions.cs`
- `src/VocabularyManager.UseCases/Validators/DIExtensions/ValidationInjectingExtensions.cs`

**Problem:** These files pull `Microsoft.Extensions.DependencyInjection.Abstractions` into the application layer — a framework dependency that violates the principle of a framework-agnostic use-case layer.

**Fix (optional):** Move both extension classes into `src/VocabularyManager.Api/DIExtensions/DependencyInjectionExtensions.cs` (the existing composition root). Remove `Microsoft.Extensions.DependencyInjection.Abstractions` from `UseCases.csproj`.

---

## 3. Additional Observations

### 3.1 Empty `Abstractions/` folder — TRIVIAL

`src/VocabularyManager.Infrastructure/Data/Repositories/Abstractions/` exists but is empty. Delete it.

### 3.2 Redundant `AngleSharp` in `Infrastructure.csproj` — TRIVIAL

`Infrastructure.csproj` already lists `AngleSharp` even though the parsers currently live in `UseCases`. After fixing 2.2 the reference will be correct; no extra action is needed.

### 3.3 No integration tests — NOTE

Only unit tests exist. A `VocabularyManager.IntegrationTests` project (xUnit + `WebApplicationFactory` + Testcontainers for PostgreSQL) would cover the repository and API layers end-to-end.

---

## 4. Prioritised Action Order

| # | Action | Effort | Impact |
|---|---|---|---|
| 1 | ~~Remove `[Required]`/`[JsonIgnore]` from entities; configure JSON options in API~~ ✓ | XS | High |
| 2 | ~~Move Oxford parsers to Infrastructure~~ ✓ | S | Medium |
| 3 | ~~Move `DbContext` registration + migrations into `Infrastructure.DependencyInjection`~~ ✓ | S | Medium |
| 4 | ~~Create `VocabularyManager.Common`; migrate shared constants~~ — dead-code files deleted; `VocabularyConstants` stays in BlazorApp (UI-only concept) ✓ | XS | Low |
| 5 | ~~Add BlazorApp-owned response models; remove `UseCases` reference from BlazorApp~~ ✓ | M | Medium |
| 6 | ~~Introduce request DTOs for write controllers~~ ✓ | M | Medium |
| 7 | ~~Move DI extension methods out of UseCases~~ ✓ | S | Low |
| 8 | ~~Delete empty `Abstractions/` folder~~ ✓ | XS | Trivial |

---

## 5. Verification Checklist

- [x] `dotnet build VocabularyManager.sln` — zero errors/warnings
- [x] `dotnet test` — all unit tests pass
- [ ] `docker-compose up` + smoke-test `DictionaryManagerAPI.http`
- [ ] Blazor WASM publish: inspect `wwwroot/_framework/` to confirm bundle size reduction (items 4–5)
