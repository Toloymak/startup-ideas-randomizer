# startup-ideas-randomizer

## AI providers

Ideas come from one of these providers. Pick it with `IdeaGeneration:Provider`:

| Provider    | What it does                                                    |
|-------------|-----------------------------------------------------------------|
| `Stub`      | Fills a fixed template with the words. No AI, instant. Default. |
| `ClaudeCli` | Runs your local `claude` CLI (`claude -p`).                     |
| `CodexCli`  | Runs your local `codex` CLI (`codex exec`).                     |

`appsettings.json` uses `Stub`. `appsettings.Development.json` uses `ClaudeCli`, so a local
`dotnet run` gets real ideas from Claude.

### How to switch

Edit the `IdeaGeneration` section in `Server/appsettings*.json`:

```json
"IdeaGeneration": {
  "Provider": "ClaudeCli",
  "TimeoutSeconds": 120,
  "ClaudeCli": { "Executable": "claude", "Model": null, "ExtraArgs": [] },
  "CodexCli":  { "Executable": "codex",  "Model": null, "ExtraArgs": [] }
}
```

Or override it with an environment variable for one run:

```bash
IdeaGeneration__Provider=CodexCli dotnet run --project Server
```

- `Executable` - program name on `PATH`, or a full path (for example `/Users/me/.local/bin/claude`).
- `Model` - optional. When empty, the CLI uses its own default model.
- `ExtraArgs` - optional extra CLI arguments, added after the built-in ones.
- `TimeoutSeconds` - the CLI process is killed after this time.

An unknown provider name stops the app at start with a clear error.

### Prerequisites

- The CLI is installed and you are logged in. Check it once in a terminal:
  `claude -p "say hi"` or `codex exec "say hi"`.
- No API key is stored in this app. The CLI uses your own login.

### What to expect

- One idea takes about 10-60 seconds.
- The CLI runs in an empty temp folder with no tools, no MCP servers and no write access.
  It only returns text.
- If the CLI fails (not logged in, not found, timeout), the API returns the error text in
  `GenerateIdeaResponse.Error`.

## Use from a local agent (MCP)

The server also works as an MCP server, so a local agent (Claude Code, Codex) can use it.
The MCP endpoint is `http://localhost:5080/mcp` (Streamable HTTP).

Tools:

- `get_random_words` - returns random words. Parameters: `count` (1-20, default 5) and
  `types` (optional list of `noun`, `verb`, `adjective`; default: all types).
- `generate_startup_idea` - makes a startup idea. Parameter: `words` (optional list).
  With no words it picks 5 random words first. Returns the words it used and the idea.

### 1. Start the server

```bash
dotnet run --project Server --launch-profile http
```

The `http` profile always uses port 5080.

### 2. Connect your agent

**Claude Code.** This repo has a `.mcp.json` file, so Claude Code started in this folder
finds the server by itself (it asks you to approve it the first time). To add it by hand:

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

Making an idea can take up to about 2 minutes, because the AI provider may run a CLI model.
The server has no time limit of its own and stops the work if the agent cancels the call.
If your agent gives up too early, raise its tool timeout:

- Claude Code: set `MCP_TOOL_TIMEOUT` (milliseconds), for example `MCP_TOOL_TIMEOUT=180000 claude`.
- Codex: the default is 300 seconds. To change it, set `tool_timeout_sec` under
  `[mcp_servers.startup-randomizer]` in `~/.codex/config.toml`.

### Security note

The MCP endpoint is for local use only. It listens on `localhost` and has **no
authentication**. Do not expose it to a network.
