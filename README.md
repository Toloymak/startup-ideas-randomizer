# startup-ideas-randomizer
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
