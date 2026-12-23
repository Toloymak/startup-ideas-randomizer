# Startup Idea Randomizer Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build an ASP.NET Core 10 Blazor Auto app that picks random English words and generates startup ideas via an AI abstraction, with history stored in localStorage.

**Architecture:** Four-project solution — `Server` (ASP.NET Core 10 host + Blazor server + API endpoints), `Client` (Blazor WASM), `Shared` (DTO contracts), `Application` (business logic: dictionary + AI abstraction). Blazor Auto renders SSR immediately, then switches to WASM. All AI calls go through the Server to protect future API keys.

**Tech Stack:** .NET 10, ASP.NET Core, Blazor Auto (InteractiveAuto), MudBlazor, Refit, xUnit, FluentAssertions

---

## File Map

```
StartupRandomizer.sln
├── Server/
│   ├── Server.csproj
│   ├── Program.cs
│   ├── Components/
│   │   ├── App.razor
│   │   ├── Routes.razor
│   │   └── _Imports.razor
│   └── Endpoints/
│       ├── IEndpointDefinition.cs
│       ├── EndpointExtensions.cs
│       ├── WordsEndpoint.cs
│       └── IdeasEndpoint.cs
├── Client/
│   ├── Client.csproj
│   ├── Program.cs
│   ├── _Imports.razor
│   ├── Layout/
│   │   └── MainLayout.razor
│   ├── Pages/
│   │   └── Home.razor
│   └── Services/
│       ├── IApiClient.cs
│       └── LocalHistoryService.cs
├── Shared/
│   ├── Shared.csproj
│   └── Models/
│       ├── WordsResponse.cs
│       ├── GenerateIdeaRequest.cs
│       ├── GenerateIdeaResponse.cs
│       ├── HistoryEntry.cs
│       └── IdeaRecord.cs
├── Application/
│   ├── Application.csproj
│   ├── ApplicationCompositionRoot.cs
│   ├── Dictionary/
│   │   ├── IDictionaryService.cs
│   │   ├── WordTypes.cs
│   │   ├── WordDictionaryService.cs
│   │   └── Resources/
│   │       ├── nouns.txt
│   │       ├── verbs.txt
│   │       └── adjectives.txt
│   └── IdeaGeneration/
│       ├── IStartupIdeaGenerator.cs
│       └── StubIdeaGenerator.cs
└── Tests/
    ├── Tests.csproj
    └── Dictionary/
        └── WordDictionaryServiceTests.cs
```

---

## Task 1: Initialize Solution and Projects

**Files:**
- Create: `StartupRandomizer.sln`
- Create: `Server/Server.csproj`
- Create: `Client/Client.csproj`
- Create: `Shared/Shared.csproj`
- Create: `Application/Application.csproj`
- Create: `Tests/Tests.csproj`

- [ ] **Step 1: Create solution and scaffold projects**

Run from `/Users/bro/Code/startup-ideas-randomizer`:

```bash
dotnet new sln -n StartupRandomizer

dotnet new web -n Server -f net10.0
dotnet new blazorwasm -n Client -f net10.0
dotnet new classlib -n Shared -f net10.0
dotnet new classlib -n Application -f net10.0
dotnet new xunit -n Tests -f net10.0

dotnet sln StartupRandomizer.sln add Server/Server.csproj
dotnet sln StartupRandomizer.sln add Client/Client.csproj
dotnet sln StartupRandomizer.sln add Shared/Shared.csproj
dotnet sln StartupRandomizer.sln add Application/Application.csproj
dotnet sln StartupRandomizer.sln add Tests/Tests.csproj
```

- [ ] **Step 2: Add project references**

```bash
# Server depends on Application, Shared, and Client (for WASM bundle)
dotnet add Server/Server.csproj reference Application/Application.csproj
dotnet add Server/Server.csproj reference Shared/Shared.csproj
dotnet add Server/Server.csproj reference Client/Client.csproj

# Client depends on Shared only
dotnet add Client/Client.csproj reference Shared/Shared.csproj

# Application depends on Shared (for WordTypes, etc.)
dotnet add Application/Application.csproj reference Shared/Shared.csproj

# Tests depend on Application and Shared
dotnet add Tests/Tests.csproj reference Application/Application.csproj
dotnet add Tests/Tests.csproj reference Shared/Shared.csproj
```

- [ ] **Step 3: Add NuGet packages**

```bash
# Server
dotnet add Server/Server.csproj package Microsoft.AspNetCore.Components.WebAssembly.Server
dotnet add Server/Server.csproj package MudBlazor

# Client
dotnet add Client/Client.csproj package MudBlazor
dotnet add Client/Client.csproj package Refit.HttpClientFactory

# Tests
dotnet add Tests/Tests.csproj package FluentAssertions
dotnet add Tests/Tests.csproj package xunit
dotnet add Tests/Tests.csproj package xunit.runner.visualstudio
```

- [ ] **Step 4: Update Client.csproj — set correct SDK and disable default launch settings**

Replace the content of `Client/Client.csproj` with:

```xml
<Project Sdk="Microsoft.NET.Sdk.BlazorWebAssembly">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <NoDefaultLaunchSettingsFile>true</NoDefaultLaunchSettingsFile>
    <StaticWebAssetProjectMode>Default</StaticWebAssetProjectMode>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="MudBlazor" Version="8.*" />
    <PackageReference Include="Refit.HttpClientFactory" Version="8.*" />
    <PackageReference Include="Microsoft.AspNetCore.Components.Authorization" Version="10.*" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\Shared\Shared.csproj" />
  </ItemGroup>
</Project>
```

- [ ] **Step 5: Update Server.csproj — add WASM server support**

Replace `Server/Server.csproj` with:

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.AspNetCore.Components.WebAssembly.Server" Version="10.*" />
    <PackageReference Include="MudBlazor" Version="8.*" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\Application\Application.csproj" />
    <ProjectReference Include="..\Client\Client.csproj" />
    <ProjectReference Include="..\Shared\Shared.csproj" />
  </ItemGroup>
</Project>
```

- [ ] **Step 6: Verify solution builds**

```bash
dotnet build StartupRandomizer.sln
```

Expected: build succeeds with warnings only (empty projects).

- [ ] **Step 7: Commit**

```bash
git add .
git commit -m "Initialize solution with Server/Client/Shared/Application/Tests projects"
```

---

## Task 2: Shared Contracts

**Files:**
- Create: `Shared/Models/WordsResponse.cs`
- Create: `Shared/Models/GenerateIdeaRequest.cs`
- Create: `Shared/Models/GenerateIdeaResponse.cs`
- Create: `Shared/Models/HistoryEntry.cs`
- Create: `Shared/Models/IdeaRecord.cs`

- [ ] **Step 1: Delete the default Class1.cs from Shared**

```bash
rm Shared/Class1.cs
```

- [ ] **Step 2: Create `Shared/Models/WordsResponse.cs`**

```csharp
namespace Shared.Models;

public record WordsResponse(IReadOnlyList<string> Words);
```

- [ ] **Step 3: Create `Shared/Models/GenerateIdeaRequest.cs`**

```csharp
namespace Shared.Models;

public record GenerateIdeaRequest(IReadOnlyList<string> Words);
```

- [ ] **Step 4: Create `Shared/Models/GenerateIdeaResponse.cs`**

```csharp
namespace Shared.Models;

public record GenerateIdeaResponse(string? Idea, string? Error);
```

- [ ] **Step 5: Create `Shared/Models/IdeaRecord.cs`**

```csharp
namespace Shared.Models;

public record IdeaRecord(string Text, DateTimeOffset GeneratedAt);
```

- [ ] **Step 6: Create `Shared/Models/HistoryEntry.cs`**

```csharp
namespace Shared.Models;

public class HistoryEntry
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required IReadOnlyList<string> Words { get; init; }
    public List<IdeaRecord> Ideas { get; init; } = [];
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
}
```

- [ ] **Step 7: Build to verify no errors**

```bash
dotnet build Shared/Shared.csproj
```

Expected: Build succeeded, 0 errors.

- [ ] **Step 8: Commit**

```bash
git add Shared/
git commit -m "Add Shared contracts: WordsResponse, GenerateIdeaRequest/Response, HistoryEntry"
```

---

## Task 3: Application — Dictionary Word Lists

**Files:**
- Create: `Application/Dictionary/Resources/nouns.txt`
- Create: `Application/Dictionary/Resources/verbs.txt`
- Create: `Application/Dictionary/Resources/adjectives.txt`
- Modify: `Application/Application.csproj`

- [ ] **Step 1: Create the Resources directory and download word lists**

```bash
mkdir -p Application/Dictionary/Resources

# Moby word lists (public domain)
curl -L https://raw.githubusercontent.com/words/moby/master/nouns.txt \
  -o Application/Dictionary/Resources/nouns.txt

curl -L https://raw.githubusercontent.com/words/moby/master/verbs.txt \
  -o Application/Dictionary/Resources/verbs.txt

curl -L https://raw.githubusercontent.com/words/moby/master/adjectives.txt \
  -o Application/Dictionary/Resources/adjectives.txt
```

Expected: three files downloaded, each with ~10k–20k words, one per line.

- [ ] **Step 2: Mark word lists as embedded resources in `Application/Application.csproj`**

Replace the content of `Application/Application.csproj` with:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>

  <ItemGroup>
    <EmbeddedResource Include="Dictionary\Resources\nouns.txt" />
    <EmbeddedResource Include="Dictionary\Resources\verbs.txt" />
    <EmbeddedResource Include="Dictionary\Resources\adjectives.txt" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\Shared\Shared.csproj" />
  </ItemGroup>
</Project>
```

- [ ] **Step 3: Verify files are embedded**

```bash
dotnet build Application/Application.csproj
```

Expected: Build succeeded. No errors.

- [ ] **Step 4: Commit**

```bash
git add Application/
git commit -m "Add Moby public-domain word lists as embedded resources (nouns, verbs, adjectives)"
```

---

## Task 4: Application — Dictionary Service

**Files:**
- Create: `Application/Dictionary/WordTypes.cs`
- Create: `Application/Dictionary/IDictionaryService.cs`
- Create: `Application/Dictionary/WordDictionaryService.cs`
- Create: `Tests/Dictionary/WordDictionaryServiceTests.cs`

- [ ] **Step 1: Write the failing tests first**

Create `Tests/Dictionary/WordDictionaryServiceTests.cs`:

```csharp
using Application.Dictionary;
using FluentAssertions;

namespace Tests.Dictionary;

public class WordDictionaryServiceTests
{
    private readonly WordDictionaryService _sut = new();

    [Theory]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(10)]
    public void GetRandomWords_ReturnsExactCount(int count)
    {
        var result = _sut.GetRandomWords(count, WordTypes.Noun | WordTypes.Verb | WordTypes.Adjective);

        result.Should().HaveCount(count);
    }

    [Fact]
    public void GetRandomWords_ReturnsOnlyNouns_WhenNounOnly()
    {
        // We can't verify POS directly, but we can verify the service doesn't throw
        // and returns results when only one type is requested.
        var result = _sut.GetRandomWords(5, WordTypes.Noun);

        result.Should().HaveCount(5);
        result.Should().AllSatisfy(w => w.Should().NotBeNullOrWhiteSpace());
    }

    [Fact]
    public void GetRandomWords_ReturnsDifferentWordsOnConsecutiveCalls()
    {
        var first = _sut.GetRandomWords(10, WordTypes.Noun | WordTypes.Verb | WordTypes.Adjective);
        var second = _sut.GetRandomWords(10, WordTypes.Noun | WordTypes.Verb | WordTypes.Adjective);

        // Statistically near-impossible to get identical sets of 10 from 30k+ words
        first.Should().NotEqual(second);
    }

    [Fact]
    public void GetRandomWords_ReturnsNoDuplicatesInSingleCall()
    {
        var result = _sut.GetRandomWords(10, WordTypes.Noun | WordTypes.Verb | WordTypes.Adjective);

        result.Distinct().Should().HaveCount(10);
    }
}
```

- [ ] **Step 2: Run tests to verify they fail (class not found)**

```bash
dotnet test Tests/Tests.csproj --filter "FullyQualifiedName~WordDictionaryServiceTests" -v minimal
```

Expected: build error — `WordDictionaryService` does not exist yet.

- [ ] **Step 3: Create `Application/Dictionary/WordTypes.cs`**

```csharp
namespace Application.Dictionary;

[Flags]
public enum WordTypes
{
    None       = 0,
    Noun       = 1 << 0,
    Verb       = 1 << 1,
    Adjective  = 1 << 2,
    All        = Noun | Verb | Adjective
}
```

- [ ] **Step 4: Create `Application/Dictionary/IDictionaryService.cs`**

```csharp
namespace Application.Dictionary;

public interface IDictionaryService
{
    IReadOnlyList<string> GetRandomWords(int count, WordTypes types);
}
```

- [ ] **Step 5: Create `Application/Dictionary/WordDictionaryService.cs`**

```csharp
using System.Reflection;

namespace Application.Dictionary;

public sealed class WordDictionaryService : IDictionaryService
{
    private readonly string[] _nouns;
    private readonly string[] _verbs;
    private readonly string[] _adjectives;

    public WordDictionaryService()
    {
        _nouns      = LoadEmbedded("Application.Dictionary.Resources.nouns.txt");
        _verbs      = LoadEmbedded("Application.Dictionary.Resources.verbs.txt");
        _adjectives = LoadEmbedded("Application.Dictionary.Resources.adjectives.txt");
    }

    public IReadOnlyList<string> GetRandomWords(int count, WordTypes types)
    {
        var pool = BuildPool(types);

        if (pool.Length < count)
            throw new InvalidOperationException(
                $"Not enough words in the selected categories ({pool.Length}) to return {count} unique words.");

        // Fisher-Yates partial shuffle — pick `count` unique items
        var indices = Enumerable.Range(0, pool.Length).ToArray();
        var result  = new string[count];

        for (var i = 0; i < count; i++)
        {
            var j = Random.Shared.Next(i, indices.Length);
            (indices[i], indices[j]) = (indices[j], indices[i]);
            result[i] = pool[indices[i]];
        }

        return result;
    }

    private string[] BuildPool(WordTypes types)
    {
        var lists = new List<string[]>();
        if (types.HasFlag(WordTypes.Noun))      lists.Add(_nouns);
        if (types.HasFlag(WordTypes.Verb))      lists.Add(_verbs);
        if (types.HasFlag(WordTypes.Adjective)) lists.Add(_adjectives);

        return lists.Count == 0
            ? []
            : lists.SelectMany(x => x).Distinct().ToArray();
    }

    private static string[] LoadEmbedded(string resourceName)
    {
        var assembly = Assembly.GetExecutingAssembly();
        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Embedded resource '{resourceName}' not found.");
        using var reader = new StreamReader(stream);

        return reader.ReadToEnd()
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(w => w.Length >= 3 && w.All(char.IsLetter))
            .ToArray();
    }
}
```

- [ ] **Step 6: Run the tests — they should pass**

```bash
dotnet test Tests/Tests.csproj --filter "FullyQualifiedName~WordDictionaryServiceTests" -v normal
```

Expected: 4 tests pass.

- [ ] **Step 7: Commit**

```bash
git add Application/Dictionary/ Tests/Dictionary/
git commit -m "Add WordDictionaryService with embedded Moby word lists and tests"
```

---

## Task 5: Application — Idea Generation Abstraction

**Files:**
- Create: `Application/IdeaGeneration/IStartupIdeaGenerator.cs`
- Create: `Application/IdeaGeneration/StubIdeaGenerator.cs`

- [ ] **Step 1: Create `Application/IdeaGeneration/IStartupIdeaGenerator.cs`**

```csharp
namespace Application.IdeaGeneration;

public interface IStartupIdeaGenerator
{
    Task<string> GenerateAsync(IReadOnlyList<string> words, CancellationToken ct = default);
}
```

- [ ] **Step 2: Create `Application/IdeaGeneration/StubIdeaGenerator.cs`**

```csharp
namespace Application.IdeaGeneration;

/// <summary>
/// Placeholder implementation. Replace with a real AI provider when ready.
/// </summary>
public sealed class StubIdeaGenerator : IStartupIdeaGenerator
{
    private static readonly string[] Templates =
    [
        "A {0}-powered platform that uses {1} to help {2} professionals {3} more effectively.",
        "An AI-driven {0} service that turns {1} into {2} for {3} enthusiasts.",
        "A subscription app where {0} meets {1}: helping users {2} their {3} goals.",
        "A marketplace connecting {0} experts with people who want to {1} through {2} and {3}.",
        "A {0} analytics tool that predicts {1} trends and automates {2} for {3} teams."
    ];

    public Task<string> GenerateAsync(IReadOnlyList<string> words, CancellationToken ct = default)
    {
        var template = Templates[Random.Shared.Next(Templates.Length)];

        // Pad words to at least 4 entries so all {0}–{3} placeholders are filled
        var padded = words.Concat(words).Take(4).ToArray();
        var idea = string.Format(template, padded[0], padded[1], padded[2], padded[3]);

        return Task.FromResult(idea);
    }
}
```

- [ ] **Step 3: Build to verify**

```bash
dotnet build Application/Application.csproj
```

Expected: Build succeeded, 0 errors.

- [ ] **Step 4: Commit**

```bash
git add Application/IdeaGeneration/
git commit -m "Add IStartupIdeaGenerator interface and StubIdeaGenerator placeholder"
```

---

## Task 6: Application — Composition Root

**Files:**
- Create: `Application/ApplicationCompositionRoot.cs`
- Delete: `Application/Class1.cs`

- [ ] **Step 1: Delete the default placeholder**

```bash
rm Application/Class1.cs
```

- [ ] **Step 2: Create `Application/ApplicationCompositionRoot.cs`**

```csharp
using Application.Dictionary;
using Application.IdeaGeneration;
using Microsoft.Extensions.DependencyInjection;

namespace Application;

public static class ApplicationCompositionRoot
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton<IDictionaryService, WordDictionaryService>();
        services.AddScoped<IStartupIdeaGenerator, StubIdeaGenerator>();
        return services;
    }
}
```

- [ ] **Step 3: Build full solution**

```bash
dotnet build StartupRandomizer.sln
```

Expected: Build succeeded, 0 errors.

- [ ] **Step 4: Commit**

```bash
git add Application/
git commit -m "Add ApplicationCompositionRoot with singleton dictionary and scoped idea generator"
```

---

## Task 7: Server — Blazor Auto Host Setup

**Files:**
- Create: `Server/Components/App.razor`
- Create: `Server/Components/Routes.razor`
- Create: `Server/Components/_Imports.razor`
- Create: `Server/Program.cs`

- [ ] **Step 1: Delete the default `Program.cs` stub and create the real one**

Replace `Server/Program.cs` with:

```csharp
using Application;
using MudBlazor.Services;
using Server.Components;
using Server.Endpoints;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddInteractiveWebAssemblyComponents();

builder.Services.AddMudServices();
builder.Services.AddApplication();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStaticFiles();
app.UseAntiforgery();

app.RegisterAllEndpoints();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(Client._Imports).Assembly);

app.Run();
```

- [ ] **Step 2: Create `Server/Components/_Imports.razor`**

```razor
@using System.Net.Http
@using Microsoft.AspNetCore.Components.Forms
@using Microsoft.AspNetCore.Components.Routing
@using Microsoft.AspNetCore.Components.Web
@using Microsoft.AspNetCore.Components.Web.Virtualization
@using MudBlazor
```

- [ ] **Step 3: Create `Server/Components/App.razor`**

```razor
<!DOCTYPE html>
<html lang="en">
<head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>Startup Idea Randomizer</title>
    <base href="/" />
    <link rel="stylesheet" href="https://fonts.googleapis.com/css?family=Roboto:300,400,500,700&display=swap" />
    <link rel="stylesheet" href="https://fonts.googleapis.com/icon?family=Material+Icons" />
    <link href="_content/MudBlazor/MudBlazor.min.css" rel="stylesheet" />
    <HeadOutlet />
</head>
<body>
    <Routes />
    <script src="_framework/blazor.web.js"></script>
    <script src="_content/MudBlazor/MudBlazor.min.js"></script>
</body>
</html>
```

- [ ] **Step 4: Create `Server/Components/Routes.razor`**

```razor
<Router AppAssembly="typeof(Program).Assembly"
        AdditionalAssemblies="[typeof(Client._Imports).Assembly]">
    <Found Context="routeData">
        <RouteView RouteData="routeData" DefaultLayout="typeof(Client.Layout.MainLayout)" />
        <FocusOnNavigate RouteData="routeData" Selector="h1" />
    </Found>
</Router>
```

- [ ] **Step 5: Build Server project**

```bash
dotnet build Server/Server.csproj
```

Expected: Build succeeded. (There will be a warning about `RegisterAllEndpoints` not existing yet — that's fine, we add it next.)

- [ ] **Step 6: Commit**

```bash
git add Server/
git commit -m "Set up Server: Blazor Auto host, App.razor, Routes.razor"
```

---

## Task 8: Server — API Endpoints

**Files:**
- Create: `Server/Endpoints/IEndpointDefinition.cs`
- Create: `Server/Endpoints/EndpointExtensions.cs`
- Create: `Server/Endpoints/WordsEndpoint.cs`
- Create: `Server/Endpoints/IdeasEndpoint.cs`

- [ ] **Step 1: Create `Server/Endpoints/IEndpointDefinition.cs`**

```csharp
namespace Server.Endpoints;

public interface IEndpointDefinition
{
    static abstract void Define(IEndpointRouteBuilder builder);
}
```

- [ ] **Step 2: Create `Server/Endpoints/EndpointExtensions.cs`**

```csharp
using System.Reflection;

namespace Server.Endpoints;

public static class EndpointExtensions
{
    public static void RegisterAllEndpoints(this IEndpointRouteBuilder app)
    {
        var endpointTypes = Assembly.GetExecutingAssembly()
            .GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false }
                        && t.IsAssignableTo(typeof(IEndpointDefinition)));

        foreach (var type in endpointTypes)
        {
            var method = type.GetMethod(nameof(IEndpointDefinition.Define),
                BindingFlags.Static | BindingFlags.Public);
            method?.Invoke(null, [app]);
        }
    }
}
```

- [ ] **Step 3: Create `Server/Endpoints/WordsEndpoint.cs`**

```csharp
using Application.Dictionary;
using Microsoft.AspNetCore.Http.HttpResults;
using Shared.Models;

namespace Server.Endpoints;

public class WordsEndpoint : IEndpointDefinition
{
    public static void Define(IEndpointRouteBuilder builder) =>
        builder.MapGet("/api/words", GetWords)
               .WithDescription("Returns N random words from the dictionary");

    private static Ok<WordsResponse> GetWords(
        IDictionaryService dictionary,
        int count = 5,
        string types = "noun,verb,adjective")
    {
        var wordTypes = ParseTypes(types);
        var words = dictionary.GetRandomWords(count, wordTypes);
        return TypedResults.Ok(new WordsResponse(words));
    }

    private static WordTypes ParseTypes(string types)
    {
        var result = WordTypes.None;
        foreach (var part in types.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            result |= part.ToLowerInvariant() switch
            {
                "noun"      => WordTypes.Noun,
                "verb"      => WordTypes.Verb,
                "adjective" => WordTypes.Adjective,
                _           => WordTypes.None
            };
        }
        return result == WordTypes.None ? WordTypes.All : result;
    }
}
```

- [ ] **Step 4: Create `Server/Endpoints/IdeasEndpoint.cs`**

```csharp
using Application.IdeaGeneration;
using Microsoft.AspNetCore.Http.HttpResults;
using Shared.Models;

namespace Server.Endpoints;

public class IdeasEndpoint : IEndpointDefinition
{
    public static void Define(IEndpointRouteBuilder builder) =>
        builder.MapPost("/api/ideas/generate", GenerateIdea)
               .WithDescription("Generates a startup idea from the provided words");

    private static async Task<Results<Ok<GenerateIdeaResponse>, BadRequest<GenerateIdeaResponse>>> GenerateIdea(
        GenerateIdeaRequest request,
        IStartupIdeaGenerator generator,
        CancellationToken ct)
    {
        if (request.Words is not { Count: > 0 })
            return TypedResults.BadRequest(new GenerateIdeaResponse(null, "At least one word is required."));

        try
        {
            var idea = await generator.GenerateAsync(request.Words, ct);
            return TypedResults.Ok(new GenerateIdeaResponse(idea, null));
        }
        catch (Exception ex)
        {
            return TypedResults.BadRequest(new GenerateIdeaResponse(null, ex.Message));
        }
    }
}
```

- [ ] **Step 5: Build the full solution**

```bash
dotnet build StartupRandomizer.sln
```

Expected: Build succeeded, 0 errors.

- [ ] **Step 6: Smoke-test the API manually**

```bash
dotnet run --project Server/Server.csproj &
sleep 3
curl -s "http://localhost:5000/api/words?count=5&types=noun,verb" | jq .
curl -s -X POST "http://localhost:5000/api/ideas/generate" \
     -H "Content-Type: application/json" \
     -d '{"words":["rocket","cloud","fast","build","smart"]}' | jq .
kill %1
```

Expected first response: `{"words":["...", "...", "...", "...", "..."]}`  
Expected second response: `{"idea":"A rocket-powered platform...","error":null}`

- [ ] **Step 7: Commit**

```bash
git add Server/Endpoints/
git commit -m "Add IEndpointDefinition pattern with WordsEndpoint and IdeasEndpoint"
```

---

## Task 9: Client — Setup, Layout, and Refit Client

**Files:**
- Create: `Client/_Imports.razor`
- Create: `Client/Layout/MainLayout.razor`
- Create: `Client/Services/IApiClient.cs`
- Modify: `Client/Program.cs`

- [ ] **Step 1: Create `Client/_Imports.razor`**

```razor
@using System.Net.Http
@using System.Net.Http.Json
@using Microsoft.AspNetCore.Components
@using Microsoft.AspNetCore.Components.Forms
@using Microsoft.AspNetCore.Components.Routing
@using Microsoft.AspNetCore.Components.Web
@using Microsoft.AspNetCore.Components.Web.Virtualization
@using Microsoft.JSInterop
@using MudBlazor
@using Client
@using Client.Layout
@using Client.Services
@using Shared.Models
```

- [ ] **Step 2: Create `Client/Layout/MainLayout.razor`**

```razor
@inherits LayoutComponentBase

<MudThemeProvider />
<MudPopoverProvider />
<MudDialogProvider />
<MudSnackbarProvider />

<MudLayout>
    <MudAppBar Color="Color.Primary" Fixed="true">
        <MudText Typo="Typo.h6">🎲 Startup Idea Randomizer</MudText>
    </MudAppBar>
    <MudMainContent>
        <MudContainer MaxWidth="MaxWidth.Medium" Class="mt-16 pt-6">
            @Body
        </MudContainer>
    </MudMainContent>
</MudLayout>
```

- [ ] **Step 3: Create `Client/Services/IApiClient.cs`**

```csharp
using Refit;
using Shared.Models;

namespace Client.Services;

public interface IApiClient
{
    [Get("/api/words")]
    Task<WordsResponse> GetWordsAsync(int count = 5, string types = "noun,verb,adjective");

    [Post("/api/ideas/generate")]
    Task<GenerateIdeaResponse> GenerateIdeaAsync(GenerateIdeaRequest request);
}
```

- [ ] **Step 4: Replace `Client/Program.cs`**

```csharp
using Client.Services;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor.Services;
using Refit;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.Services.AddMudServices();

builder.Services.AddRefitClient<IApiClient>()
    .ConfigureHttpClient(c => c.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress));

await builder.Build().RunAsync();
```

- [ ] **Step 5: Build Client project**

```bash
dotnet build Client/Client.csproj
```

Expected: Build succeeded, 0 errors.

- [ ] **Step 6: Commit**

```bash
git add Client/
git commit -m "Set up Client: MudBlazor layout, _Imports, Refit IApiClient"
```

---

## Task 10: Client — LocalHistoryService

**Files:**
- Create: `Client/Services/LocalHistoryService.cs`

- [ ] **Step 1: Create `Client/Services/LocalHistoryService.cs`**

```csharp
using System.Text.Json;
using Microsoft.JSInterop;
using Shared.Models;

namespace Client.Services;

public sealed class LocalHistoryService(IJSRuntime js)
{
    private const string StorageKey = "sir-history";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<List<HistoryEntry>> GetHistoryAsync()
    {
        try
        {
            var json = await js.InvokeAsync<string?>("localStorage.getItem", StorageKey);
            if (string.IsNullOrEmpty(json)) return [];
            return JsonSerializer.Deserialize<List<HistoryEntry>>(json, JsonOptions) ?? [];
        }
        catch
        {
            return [];
        }
    }

    /// <summary>Creates a new history entry for a fresh word set.</summary>
    public async Task<HistoryEntry> CreateEntryAsync(IReadOnlyList<string> words)
    {
        var entry = new HistoryEntry { Words = words };
        var history = await GetHistoryAsync();
        history.Insert(0, entry);
        await PersistAsync(history);
        return entry;
    }

    /// <summary>Appends a new idea to an existing entry (same word set, re-generate).</summary>
    public async Task AppendIdeaAsync(Guid entryId, string ideaText)
    {
        var history = await GetHistoryAsync();
        var entry = history.FirstOrDefault(e => e.Id == entryId);
        if (entry is null) return;

        entry.Ideas.Add(new IdeaRecord(ideaText, DateTimeOffset.UtcNow));
        await PersistAsync(history);
    }

    private async Task PersistAsync(List<HistoryEntry> history)
    {
        try
        {
            var json = JsonSerializer.Serialize(history, JsonOptions);
            await js.InvokeVoidAsync("localStorage.setItem", StorageKey, json);
        }
        catch
        {
            // localStorage unavailable (private browsing, quota exceeded) — silently ignore
        }
    }
}
```

- [ ] **Step 2: Register LocalHistoryService in `Client/Program.cs`**

Add after `builder.Services.AddMudServices();`:

```csharp
builder.Services.AddScoped<LocalHistoryService>();
```

Full updated `Client/Program.cs`:

```csharp
using Client.Services;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor.Services;
using Refit;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.Services.AddMudServices();
builder.Services.AddScoped<LocalHistoryService>();

builder.Services.AddRefitClient<IApiClient>()
    .ConfigureHttpClient(c => c.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress));

await builder.Build().RunAsync();
```

- [ ] **Step 3: Build Client**

```bash
dotnet build Client/Client.csproj
```

Expected: Build succeeded, 0 errors.

- [ ] **Step 4: Commit**

```bash
git add Client/Services/LocalHistoryService.cs Client/Program.cs
git commit -m "Add LocalHistoryService: localStorage read/write with create and append-idea"
```

---

## Task 11: Client — Home Page

**Files:**
- Create: `Client/Pages/Home.razor`

- [ ] **Step 1: Create `Client/Pages/Home.razor`**

```razor
@page "/"
@rendermode InteractiveAuto
@inject IApiClient ApiClient
@inject LocalHistoryService HistoryService
@inject ISnackbar Snackbar

<PageTitle>Startup Idea Randomizer</PageTitle>

<MudStack Spacing="4">

    @* ── Controls row ── *@
    <MudPaper Class="pa-4" Elevation="2">
        <MudStack Spacing="3">

            <MudStack Row="true" AlignItems="AlignItems.Center" Spacing="3" Wrap="Wrap.Wrap">
                <MudNumericField @bind-Value="_wordCount"
                                 Label="Word count"
                                 Min="3" Max="10"
                                 Style="max-width:120px" />

                <MudToggleGroup T="string" @bind-Values="_selectedTypes"
                                MultiSelection="true" SelectionMode="ToggleSelectionMode.MultiSelection"
                                Color="Color.Primary">
                    <MudToggleItem Value="@("noun")">Nouns</MudToggleItem>
                    <MudToggleItem Value="@("verb")">Verbs</MudToggleItem>
                    <MudToggleItem Value="@("adjective")">Adjectives</MudToggleItem>
                </MudToggleGroup>
            </MudStack>

            @* ── Current word chips ── *@
            @if (_currentWords.Count > 0)
            {
                <MudStack Row="true" Wrap="Wrap.Wrap" Spacing="1">
                    @foreach (var word in _currentWords)
                    {
                        <MudChip T="string" Color="Color.Secondary"
                                 OnClose="@(() => RemoveWord(word))">@word</MudChip>
                    }
                </MudStack>
            }

            @* ── Manual word input ── *@
            <MudTextField @bind-Value="_manualWord"
                          Label="Type a word and press Enter to add"
                          Immediate="true"
                          OnKeyDown="HandleManualKeyDown"
                          Adornment="Adornment.End"
                          AdornmentIcon="@Icons.Material.Filled.Add"
                          OnAdornmentClick="AddManualWord" />

            @* ── Action buttons ── *@
            <MudStack Row="true" Spacing="2">
                <MudButton Variant="Variant.Filled"
                           Color="Color.Primary"
                           StartIcon="@Icons.Material.Filled.Shuffle"
                           OnClick="GetWordsAsync"
                           Disabled="_loadingWords">
                    @if (_loadingWords)
                    {
                        <MudProgressCircular Size="Size.Small" Indeterminate="true" Class="mr-2" />
                    }
                    Get Words
                </MudButton>

                <MudButton Variant="Variant.Filled"
                           Color="Color.Secondary"
                           StartIcon="@Icons.Material.Filled.AutoAwesome"
                           OnClick="GenerateIdeaAsync"
                           Disabled="_currentWords.Count == 0 || _generatingIdea">
                    @if (_generatingIdea)
                    {
                        <MudProgressCircular Size="Size.Small" Indeterminate="true" Class="mr-2" />
                    }
                    Generate Idea
                </MudButton>
            </MudStack>

        </MudStack>
    </MudPaper>

    @* ── Latest generated idea ── *@
    @if (_latestIdea is not null)
    {
        <MudAlert Severity="Severity.Info" Icon="@Icons.Material.Filled.Lightbulb">
            <MudText>@_latestIdea</MudText>
        </MudAlert>
    }

    @* ── History ── *@
    @if (_history.Count > 0)
    {
        <MudText Typo="Typo.h6">History</MudText>

        @foreach (var entry in _history)
        {
            <MudPaper @key="entry.Id" Class="pa-3" Elevation="1">
                <MudStack Spacing="2">
                    <MudStack Row="true" Wrap="Wrap.Wrap" Spacing="1">
                        @foreach (var word in entry.Words)
                        {
                            <MudChip T="string" Color="Color.Primary" Size="Size.Small"
                                     OnClick="@(() => LoadWords(entry))">@word</MudChip>
                        }
                    </MudStack>

                    @foreach (var idea in entry.Ideas)
                    {
                        <MudStack Row="true" Spacing="1" AlignItems="AlignItems.Start">
                            <MudIcon Icon="@Icons.Material.Filled.Lightbulb"
                                     Size="Size.Small" Color="Color.Warning" Class="mt-1" />
                            <MudText Typo="Typo.body2">@idea.Text</MudText>
                        </MudStack>
                    }
                </MudStack>
            </MudPaper>
        }
    }

</MudStack>

@code {
    private int _wordCount = 5;
    private IReadOnlyCollection<string> _selectedTypes = ["noun", "verb", "adjective"];
    private List<string> _currentWords = [];
    private string _manualWord = string.Empty;

    private bool _loadingWords;
    private bool _generatingIdea;

    private string? _latestIdea;
    private Guid? _currentEntryId;

    private List<HistoryEntry> _history = [];

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            _history = await HistoryService.GetHistoryAsync();
            StateHasChanged();
        }
    }

    private async Task GetWordsAsync()
    {
        _loadingWords = true;
        try
        {
            var types = string.Join(",", _selectedTypes.DefaultIfEmpty("noun,verb,adjective"));
            var response = await ApiClient.GetWordsAsync(_wordCount, types);
            _currentWords = response.Words.ToList();
            _currentEntryId = null;   // New word set = new history entry
            _latestIdea = null;
        }
        catch (Exception ex)
        {
            Snackbar.Add($"Failed to fetch words: {ex.Message}", Severity.Error);
        }
        finally
        {
            _loadingWords = false;
        }
    }

    private async Task GenerateIdeaAsync()
    {
        if (_currentWords.Count == 0) return;

        _generatingIdea = true;
        try
        {
            var response = await ApiClient.GenerateIdeaAsync(new GenerateIdeaRequest(_currentWords));

            if (response.Error is not null)
            {
                Snackbar.Add(response.Error, Severity.Error);
                return;
            }

            _latestIdea = response.Idea;

            // Persist to history
            if (_currentEntryId is null)
            {
                var entry = await HistoryService.CreateEntryAsync(_currentWords);
                _currentEntryId = entry.Id;
                _history.Insert(0, entry);
            }

            if (_latestIdea is not null)
            {
                await HistoryService.AppendIdeaAsync(_currentEntryId.Value, _latestIdea);

                // Update in-memory history list to reflect new idea
                var existing = _history.FirstOrDefault(e => e.Id == _currentEntryId);
                existing?.Ideas.Add(new IdeaRecord(_latestIdea, DateTimeOffset.UtcNow));
            }
        }
        catch (Exception ex)
        {
            Snackbar.Add($"Failed to generate idea: {ex.Message}", Severity.Error);
        }
        finally
        {
            _generatingIdea = false;
        }
    }

    private void RemoveWord(string word)
    {
        _currentWords.Remove(word);
        _currentEntryId = null;   // Words changed → next generate creates new entry
        _latestIdea = null;
    }

    private void HandleManualKeyDown(KeyboardEventArgs e)
    {
        if (e.Key == "Enter") AddManualWord();
    }

    private void AddManualWord()
    {
        var word = _manualWord.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(word) || _currentWords.Contains(word)) return;

        _currentWords.Add(word);
        _manualWord = string.Empty;
        _currentEntryId = null;   // Words changed → next generate creates new entry
        _latestIdea = null;
    }

    private void LoadWords(HistoryEntry entry)
    {
        _currentWords = entry.Words.ToList();
        _currentEntryId = entry.Id;
        _latestIdea = entry.Ideas.LastOrDefault()?.Text;
    }
}
```

- [ ] **Step 2: Build the full solution**

```bash
dotnet build StartupRandomizer.sln
```

Expected: Build succeeded, 0 errors.

- [ ] **Step 3: Run the app and verify end-to-end**

```bash
dotnet run --project Server/Server.csproj
```

Open `http://localhost:5000` in a browser.

Verify:
- Page loads with the app bar "🎲 Startup Idea Randomizer"
- "Get Words" button returns 5 random words as chips
- "Generate Idea" button sends words to API and displays a result
- Generating again with same words appends a second idea under the same entry in history
- "Get Words" again creates a new separate entry in history
- Typing a word in the text field and pressing Enter adds it as a chip
- Clicking an X on a chip removes it
- Clicking on a history word-set loads those words back into the form
- After reload, history is still visible (persisted in localStorage)

- [ ] **Step 4: Commit**

```bash
git add Client/Pages/Home.razor
git commit -m "Add Home page: word controls, idea generation, localStorage history"
```

---

## Task 12: Final Polish and Tests Run

- [ ] **Step 1: Run all tests**

```bash
dotnet test StartupRandomizer.sln -v normal
```

Expected: All 4 tests in `Tests` project pass.

- [ ] **Step 2: Verify `dotnet format` passes cleanly**

```bash
dotnet format StartupRandomizer.sln --verify-no-changes
```

Fix any formatting issues reported, then re-run.

- [ ] **Step 3: Final commit**

```bash
git add .
git commit -m "Final wiring: all projects build, tests pass, app runs end-to-end"
```
