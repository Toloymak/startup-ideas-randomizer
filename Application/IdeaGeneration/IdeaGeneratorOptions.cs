namespace Application.IdeaGeneration;

/// <summary>
/// Settings for idea generation, bound from the "IdeaGeneration" config section.
/// </summary>
public sealed class IdeaGeneratorOptions
{
    public const string SectionName = "IdeaGeneration";

    /// <summary>Which generator to use. See <see cref="IdeaProviders"/>.</summary>
    public string Provider { get; set; } = IdeaProviders.Stub;

    /// <summary>How long one CLI call may run before it is killed.</summary>
    public int TimeoutSeconds { get; set; } = 120;

    public CliProviderOptions ClaudeCli { get; set; } = new() { Executable = "claude" };

    public CliProviderOptions CodexCli { get; set; } = new() { Executable = "codex" };
}

/// <summary>
/// Settings for one local CLI provider.
/// </summary>
public sealed class CliProviderOptions
{
    /// <summary>Program name (looked up on PATH) or full path to the CLI.</summary>
    public string Executable { get; set; } = string.Empty;

    /// <summary>Optional model name. When empty, the CLI uses its own default model.</summary>
    public string? Model { get; set; }

    /// <summary>Extra arguments added after the built-in ones.</summary>
    public List<string> ExtraArgs { get; set; } = [];
}

/// <summary>
/// Supported values for <see cref="IdeaGeneratorOptions.Provider"/>.
/// </summary>
public static class IdeaProviders
{
    public const string Stub = "Stub";
    public const string ClaudeCli = "ClaudeCli";
    public const string CodexCli = "CodexCli";

    public static readonly IReadOnlyList<string> All = [Stub, ClaudeCli, CodexCli];
}
