using Microsoft.Extensions.Options;

namespace Application.IdeaGeneration.Cli;

/// <summary>
/// Generates ideas with the local <c>codex</c> CLI (<c>codex exec</c>).
/// The child runs in a read-only sandbox, without user config (so no MCP servers), and
/// without saving the session. On stdout it prints only the final answer.
/// </summary>
public sealed class CodexCliIdeaGenerator(ICliProcessRunner runner, IOptions<IdeaGeneratorOptions> options)
    : CliIdeaGenerator(runner, options)
{
    protected override string DisplayName => "codex CLI";

    protected override CliProviderOptions ProviderOptions(IdeaGeneratorOptions options) => options.CodexCli;

    protected override IReadOnlyList<string> BuildArguments(CliProviderOptions provider, string workingDirectory)
    {
        var args = new List<string>
        {
            "exec",
            "--sandbox", "read-only",       // model commands cannot write anything
            "--skip-git-repo-check",        // the temp working dir is not a git repo
            "--ephemeral",                  // do not save the session to disk
            "--ignore-user-config",         // skip ~/.codex/config.toml (MCP servers live there); auth still works
            "--ignore-rules",               // skip user and project execpolicy rules
            "--color", "never",
            "--cd", workingDirectory,
        };

        if (!string.IsNullOrWhiteSpace(provider.Model))
            args.AddRange(["--model", provider.Model]);

        args.AddRange(provider.ExtraArgs);

        args.Add("-");                      // read the prompt from stdin
        return args;
    }
}
