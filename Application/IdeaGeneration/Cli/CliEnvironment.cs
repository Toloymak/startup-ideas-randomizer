namespace Application.IdeaGeneration.Cli;

/// <summary>
/// Environment variables that must not reach a child CLI.
/// </summary>
public static class CliEnvironment
{
    /// <summary>
    /// Variables that Claude Code sets for its own session. If the server runs inside a
    /// Claude Code terminal, the child would inherit them, think it is a nested session
    /// and may refuse to start or attach to the parent session. Auth and config variables
    /// (for example CLAUDE_CONFIG_DIR or ANTHROPIC_API_KEY) are kept on purpose.
    /// </summary>
    public static readonly IReadOnlyList<string> VariablesToRemove =
    [
        "CLAUDECODE",
        "CLAUDE_CODE_ENTRYPOINT",
        "CLAUDE_CODE_SSE_PORT",
        "CLAUDE_CODE_SESSION_ID",
        "CLAUDE_CODE_CHILD_SESSION",
        "CLAUDE_CODE_BRIDGE_SESSION_ID",
        "CLAUDE_CODE_MESSAGING_SOCKET",
        "CLAUDE_CODE_MESSAGING_TOKEN",
        "CLAUDE_CODE_SESSION_ATTENDED",
        "CLAUDE_CODE_EXECPATH",
        "CLAUDE_CODE_CHILD_NOTES_DIR",
        "CLAUDE_CODE_PLUGIN_DIRS",
        "CLAUDE_PID",
    ];
}
