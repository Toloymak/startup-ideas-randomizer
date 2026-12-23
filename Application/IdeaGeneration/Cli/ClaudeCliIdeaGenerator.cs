using Microsoft.Extensions.Options;

namespace Application.IdeaGeneration.Cli;

/// <summary>
/// Generates ideas with the local <c>claude</c> CLI in print mode (<c>claude -p</c>).
/// The child gets no tools, no MCP servers and no customizations: it only returns text.
/// </summary>
public sealed class ClaudeCliIdeaGenerator(ICliProcessRunner runner, IOptions<IdeaGeneratorOptions> options)
    : CliIdeaGenerator(runner, options)
{
    /// <summary>An empty MCP config. With --strict-mcp-config, no MCP server is loaded at all.</summary>
    public const string EmptyMcpConfig = """{"mcpServers":{}}""";

    protected override string DisplayName => "claude CLI";

    protected override CliProviderOptions ProviderOptions(IdeaGeneratorOptions options) => options.ClaudeCli;

    protected override IReadOnlyList<string> BuildArguments(CliProviderOptions provider, string workingDirectory)
    {
        var args = new List<string>
        {
            "-p",                                   // print mode: read prompt from stdin, print answer, exit
            "--output-format", "text",
            "--safe-mode",                          // no CLAUDE.md, skills, plugins, hooks or MCP servers
            "--tools", "",                          // no built-in tools
            "--strict-mcp-config",                  // ignore all MCP configs except --mcp-config ...
            "--mcp-config", EmptyMcpConfig,         // ... which is empty
            "--permission-mode", "dontAsk",         // never ask; deny anything not allowed
            "--no-session-persistence",             // do not save the session to disk
            "--disable-slash-commands",
        };

        if (!string.IsNullOrWhiteSpace(provider.Model))
            args.AddRange(["--model", provider.Model]);

        args.AddRange(provider.ExtraArgs);
        return args;
    }
}
