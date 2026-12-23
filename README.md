# Startup Idea Randomizer

Pick a few random English words and turn them into a startup idea. The idea is written by the `claude` or `codex` CLI that you already have on your computer.

| Light theme | Dark theme |
|-------------|------------|
| ![Light theme with a generated idea](docs/images/ui-light.jpg) | ![Dark theme with a generated idea and history](docs/images/ui-dark.jpg) |

## Features

- Random words: nouns, verbs and adjectives. You choose how many and which types.
- You can also type your own words.
- Optional **Extra condition** (for example "Only software products", up to 300 characters). Every new idea must follow it. It is saved in your browser (`localStorage`, key `sir-condition`).
- Ideas come from your local `claude` or `codex` CLI. The app stores no API keys.
- A `Stub` provider gives instant template ideas with no AI.
- History is saved in your browser (`localStorage`, key `sir-history`). Press **Load** to bring an old idea back.
- Copy-idea button, light and dark theme, works on phones.
- While the AI works, a waiting card shows a timer.
- Built-in MCP server, so a local agent (Claude Code, Codex) can use the tools.

## How it works

```
Browser (Blazor UI) ──┐
                      ├──> Server ──> Application ──> claude / codex CLI
Local agent (MCP) ────┘    (API + /mcp)  (words + idea generators)
```

- The browser app is Blazor `InteractiveAuto`. The first page is rendered on the server. Then it runs as WebAssembly.
- The server has the API endpoints and the MCP endpoint.
- The `Application` project holds the word lists and the idea generators.
- For `ClaudeCli` and `CodexCli`, the server starts the CLI as a child process, sends a prompt, and reads the text answer.
- The child CLI runs with no tools and no MCP servers, in a temp folder, and cannot write files. Claude Code session variables are removed from its environment. So if you call this app's MCP from Claude Code, the idea request does not loop back into the MCP.

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- For real AI ideas: the `claude` CLI or the `codex` CLI, installed and logged in.

Check your CLI once in a terminal:

```bash
claude -p "say hi"
codex exec "say hi"
```

## Quick start

```bash
git clone https://github.com/Toloymak/startup-ideas-randomizer.git
cd startup-ideas-randomizer
dotnet run --project Server
```

Open http://localhost:5080.

`dotnet run` uses the first launch profile (`http`). It sets the `Development` environment and port 5080. In `Development` the provider is `ClaudeCli`, so you need the `claude` CLI logged in. No CLI? Use the `Stub` provider:

```bash
IdeaGeneration__Provider=Stub dotnet run --project Server
```

## Configuration

Settings are in the `IdeaGeneration` section of `Server/appsettings.json`. `Server/appsettings.Development.json` overrides the provider.

| Provider    | What it does                                                    |
|-------------|-----------------------------------------------------------------|
| `Stub`      | Fills a fixed template with the words. No AI, instant.          |
| `ClaudeCli` | Runs your local `claude` CLI (`claude -p`).                     |
| `CodexCli`  | Runs your local `codex` CLI (`codex exec`).                     |

`appsettings.json` uses `Stub`. `appsettings.Development.json` uses `ClaudeCli`.

```json
"IdeaGeneration": {
  "Provider": "ClaudeCli",
  "TimeoutSeconds": 120,
  "ClaudeCli": { "Executable": "claude", "Model": null, "ExtraArgs": [] },
  "CodexCli":  { "Executable": "codex",  "Model": null, "ExtraArgs": [] }
}
```

- `Provider` - `Stub`, `ClaudeCli` or `CodexCli`.
- `TimeoutSeconds` - the CLI process is killed after this time. Must be more than 0.
- `Executable` - program name on `PATH`, or a full path (for example `/Users/me/.local/bin/claude`).
- `Model` - optional. When empty, the CLI uses its own default model.
- `ExtraArgs` - optional extra CLI arguments, added after the built-in ones.

An unknown provider name or a bad value stops the app at start with a clear error.

To change a setting for one run, use an environment variable. Use `__` in place of `:` in the name:

```bash
IdeaGeneration__Provider=CodexCli dotnet run --project Server
IdeaGeneration__TimeoutSeconds=180 dotnet run --project Server
```

One idea usually takes 5-15 seconds, sometimes up to a minute. If the CLI fails (not logged in, not found, timeout), the API returns the error text in the `error` field.

## Use from a local agent (MCP)

The server is also an MCP server, so a local agent can use it. The endpoint is `http://localhost:5080/mcp` (Streamable HTTP).

Tools:

- `get_random_words` - returns random words. Parameters: `count` (1-20, default 5) and `types` (optional list of `noun`, `verb`, `adjective`; default: all types).
- `generate_startup_idea` - makes a startup idea. Parameters: `words` (optional list) and `condition` (optional extra condition the idea must follow, for example "Only software products", up to 300 characters). With no words, it picks 5 random words first. Returns the words and the condition it used and the idea.

### 1. Start the server

```bash
dotnet run --project Server --launch-profile http
```

The `http` profile always uses port 5080.

### 2. Connect your agent

**Claude Code.** This repo has a `.mcp.json` file. Claude Code started in this folder finds the server by itself (it asks you to approve it the first time). To add it by hand:

```bash
claude mcp add --transport http startup-randomizer http://localhost:5080/mcp
```

**Codex:**

```bash
codex mcp add startup-randomizer --url http://localhost:5080/mcp
```

### 3. Example prompts

- "Use startup-randomizer to get 7 random nouns."
- "Get 4 random verbs and adjectives, then make a startup idea from them."
- "Generate a startup idea from the words coffee, drone and taxes."
- "Give me 3 startup ideas, each from new random words."

### Timeouts

Making an idea can take up to about 2 minutes, because the provider may run a CLI model. The server has no time limit of its own for the MCP call. It stops the work if the agent cancels the call. If your agent gives up too early, raise its tool timeout:

- Claude Code: set `MCP_TOOL_TIMEOUT` (milliseconds), for example `MCP_TOOL_TIMEOUT=180000 claude`.
- Codex: the default is 300 seconds. To change it, set `tool_timeout_sec` under `[mcp_servers.startup-randomizer]` in `~/.codex/config.toml`.

### Security note

The MCP endpoint is for local use only. It listens on `localhost` and has **no authentication**. Do not expose it to a network.

## API reference

### `GET /api/words`

Query parameters:

- `count` - how many words. Default 5. Must be 1 or more. A value above 20 is cut to 20.
- `types` - comma-separated list of `noun`, `verb`, `adjective`. Default: all.

```bash
curl "http://localhost:5080/api/words?count=5&types=noun,verb,adjective"
```

If `count` is 0 or less, the API returns `400` with a ProblemDetails body.

### `POST /api/ideas/generate`

```bash
curl -X POST http://localhost:5080/api/ideas/generate \
  -H "Content-Type: application/json" \
  -d '{"words":["coffee","drone","taxes"],"condition":"Only software products"}'
```

`condition` is optional (up to 300 characters after trim). A longer one gives `400`.

Success:

```json
{ "idea": "...", "error": null }
```

On failure the API returns `400` with the message in `error`.

## Project structure

| Project | Content |
|---------|---------|
| `Server` | Host: API endpoints, MCP server, Blazor host. |
| `Client` | Blazor WebAssembly UI (MudBlazor, Refit, `LocalHistoryService`). |
| `Shared` | DTOs shared by the server and the client. |
| `Application` | `WordDictionaryService` with embedded word lists, idea generators (`Stub`, `ClaudeCli`, `CodexCli`) and the process runner. |
| `Tests` | xUnit and FluentAssertions tests. |

The solution file is `StartupRandomizer.sln`.

## Running tests

```bash
dotnet test
```

## Word lists and licenses

The word lists are in `Application/Dictionary/Resources` and are embedded in `Application.dll`. They are built from [wordfreq](https://github.com/rspeer/wordfreq) (word frequency, data under CC BY-SA 4.0) and [WordNet](https://wordnet.princeton.edu/) (part of speech). See [SOURCES.md](Application/Dictionary/Resources/SOURCES.md) for all sources, licenses and how the lists were made.

## Docs

The design docs are in `docs/superpowers`:

- [Design spec](docs/superpowers/specs/2026-04-15-startup-randomizer-design.md)
- [Implementation plan](docs/superpowers/plans/2026-04-16-startup-randomizer.md)

They were written before the MCP server and the CLI providers existed. This README is the up-to-date description.

## License

The project code is under the [MIT License](LICENSE). The word list data has its own licenses. See [SOURCES.md](Application/Dictionary/Resources/SOURCES.md).
