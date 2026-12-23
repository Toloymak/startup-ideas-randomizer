# Startup Idea Randomizer — Design Spec

**Date:** 2026-04-15  
**Status:** Approved

---

## Overview

A web application that picks N random English words from an open-source dictionary and sends them to an AI service to generate a startup idea. Users can regenerate ideas for the same word set multiple times, or get a new set of words. History is persisted in localStorage — no backend storage, no authentication.

---

## Solution Structure

```
StartupRandomizer.sln
├── Server/              ← ASP.NET Core 10 host: Program.cs, endpoints, DI, Blazor server-side rendering
├── Client/              ← Blazor WASM: pages, components, localStorage service
├── Shared/              ← DTOs and API contracts (referenced by both Server and Client)
└── Application/         ← Business logic: dictionary service, idea generator abstraction
```

### Project responsibilities

| Project | SDK | Responsibility |
|---|---|---|
| `Server` | `Microsoft.NET.Sdk.Web` | Host, API endpoints (`IEndpointDefinition`), Blazor Auto wiring, DI composition root |
| `Client` | `Microsoft.NET.Sdk.BlazorWebAssembly` | Pages, MudBlazor components, Refit API client, localStorage |
| `Shared` | `Microsoft.NET.Sdk` | `WordsResponse`, `GenerateIdeaRequest`, `GenerateIdeaResponse`, `HistoryEntry` |
| `Application` | `Microsoft.NET.Sdk` | `IDictionaryService`, `WordDictionaryService`, `IStartupIdeaGenerator`, `StubIdeaGenerator` |

---

## Architecture

### Blazor Auto Render Mode

- `Server` hosts the Blazor app and serves the initial SSR page immediately
- WASM bundle loads in the background; once ready, interactive components switch to WASM
- Configured via `AddInteractiveAutoComponents()` / `@rendermode InteractiveAuto` on the root component
- API calls always go to the same `Server` origin — no CORS issues

### API Endpoints (Server)

```
GET  /api/words?count=5&types=noun,verb,adjective
     → WordsResponse { Words: string[] }

POST /api/ideas/generate
     Body: GenerateIdeaRequest { Words: string[] }
     → GenerateIdeaResponse { Idea: string }
```

Both endpoints are thin — they delegate entirely to `Application` services.  
Implemented via `IEndpointDefinition` pattern (same as reference project).

### Application Layer

```csharp
// Dictionary
public interface IDictionaryService
{
    IReadOnlyList<string> GetRandomWords(int count, WordTypes types);
}

// Loaded once at startup into a singleton from an embedded word list file.
// Source: dwyl/english-words (open-source, 479k words, split by part of speech)
public class WordDictionaryService : IDictionaryService { ... }

// Idea generation
public interface IStartupIdeaGenerator
{
    Task<string> GenerateAsync(IReadOnlyList<string> words, CancellationToken ct);
}

// Stub implementation — returns a deterministic fake idea.
// Replace with ClaudeIdeaGenerator / OpenAiIdeaGenerator when ready.
public class StubIdeaGenerator : IStartupIdeaGenerator { ... }
```

### Client Layer

```csharp
// Refit client — auto-generated HTTP calls to Server API
public interface IApiClient
{
    [Get("/api/words")]
    Task<WordsResponse> GetWordsAsync(int count, string types);

    [Post("/api/ideas/generate")]
    Task<GenerateIdeaResponse> GenerateIdeaAsync(GenerateIdeaRequest request);
}

// localStorage persistence
public class LocalHistoryService
{
    // Reads/writes via IJSRuntime
    Task<List<HistoryEntry>> GetHistoryAsync();
    Task SaveEntryAsync(HistoryEntry entry);     // new word set → new entry
    Task AppendIdeaAsync(Guid entryId, IdeaRecord idea); // same words → append idea
}
```

---

## Data Model (localStorage)

Key: `sir-history`

```json
[
  {
    "id": "uuid",
    "words": ["rocket", "banana", "cloud", "fast", "build"],
    "ideas": [
      { "text": "A logistics SaaS that...", "generatedAt": "2026-04-15T14:32:00Z" },
      { "text": "An urban analytics platform...", "generatedAt": "2026-04-15T14:33:10Z" }
    ],
    "createdAt": "2026-04-15T14:32:00Z"
  }
]
```

### Entry lifecycle

- A **new entry** is created when the user gets a new set of words (via "Get Words" or manual input).
- Each click of **"Generate Idea"** appends a new `IdeaRecord` to the current entry (same word set).
- The current entry's `id` is held in component state; cleared when words change.

---

## UI — Main Page (`/`)

Single page. Layout (top to bottom):

1. **Word controls**
   - Count selector (3–10, default 5)
   - Part-of-speech toggles: Noun / Verb / Adjective
   - Word chips — current set of words
   - `[🔀 Get Words]` button — fetches new random words from API
   - Tag input — user can type custom words (replaces the current set)

2. **`[✨ Generate Idea]` button**
   - Shows spinner while waiting; remains clickable again immediately after response
   - Disabled only if no words are present

3. **Current result** — the latest generated idea displayed prominently

4. **History panel**
   - Each entry: word chips + list of generated ideas beneath them
   - Clicking a word set loads those words back into the form
   - Most recent entry at the top

---

## Dictionary Source

**[dwyl/english-words](https://github.com/dwyl/english-words)** — MIT license, 479k English words.  
Filtered files: `words_noun.txt`, `words_verb.txt`, `words_alpha.txt` (adjectives approximated).  
Loaded at startup into memory as three `HashSet<string>` — random selection via `Random.Shared`.

---

## Technology Stack

| Concern | Choice |
|---|---|
| Framework | .NET 10, ASP.NET Core |
| Blazor mode | Interactive Auto (SSR → WASM) |
| UI components | MudBlazor |
| HTTP client (Client) | Refit |
| AI abstraction | `IStartupIdeaGenerator` (stub only for now) |
| Persistence | Browser localStorage via `IJSRuntime` |
| Dictionary | dwyl/english-words (embedded in Server) |
| Database | None |
| Authentication | None |

---

## Error Handling

- **Dictionary load failure** — Server fails to start (words file is embedded, so only possible if corrupted build).
- **AI timeout / error** — `GenerateIdeaResponse` includes an `Error` field; Client shows MudBlazor snackbar.
- **localStorage unavailable** — `LocalHistoryService` catches JS exceptions, history silently disabled.

---

## Out of Scope (YAGNI)

- Real AI provider implementation (added later by swapping `IStartupIdeaGenerator` registration)
- User accounts / cross-device sync
- Sharing ideas via URL
- Rating / favouriting ideas
- Backend history storage
