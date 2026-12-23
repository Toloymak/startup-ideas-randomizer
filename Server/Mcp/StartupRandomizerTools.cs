using System.ComponentModel;
using Application.Dictionary;
using Application.IdeaGeneration;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using Server.Common;
using Shared.Models;

namespace Server.Mcp;

/// <summary>
/// MCP tools that let a local agent (Claude Code, Codex, ...) use the randomizer.
/// The agent only sees the descriptions below, so keep them clear.
/// </summary>
[McpServerToolType]
public sealed class StartupRandomizerTools(IDictionaryService dictionary, IStartupIdeaGenerator generator)
{
    public const int DefaultWordCount = 5;
    public const int MinWordCount = 1;
    public const int MaxWordCount = 20;

    [McpServerTool(Name = "get_random_words", ReadOnly = true, Idempotent = false, OpenWorld = false)]
    [Description("Returns random English words from the dictionary. Use it to get inspiration words for a startup idea. Fast, does not call an AI model.")]
    public async Task<RandomWordsResult> GetRandomWordsAsync(
        [Description("How many words to return. Whole number from 1 to 20. Default: 5.")]
        int count = DefaultWordCount,
        [Description("Optional word types to pick from: \"noun\", \"verb\", \"adjective\". Example: [\"noun\", \"verb\"]. Leave empty to use all types. Unknown values are ignored.")]
        string[]? types = null,
        CancellationToken ct = default)
    {
        if (count is < MinWordCount or > MaxWordCount)
            throw new McpException($"count must be between {MinWordCount} and {MaxWordCount}, got {count}.");

        var words = await dictionary.GetRandomWordsAsync(count, WordTypesParser.Parse(types), ct);
        return new RandomWordsResult(words);
    }

    [McpServerTool(Name = "generate_startup_idea", ReadOnly = true, Idempotent = false, OpenWorld = true)]
    [Description("Generates a short startup idea from a list of words. If no words are given, it first picks 5 random words. An optional extra condition limits what kind of idea it makes. Returns the words and condition it used and the idea text. Can be slow: it may call an AI model and take up to about 2 minutes.")]
    public async Task<StartupIdeaResult> GenerateStartupIdeaAsync(
        [Description("Optional words to build the idea from, for example the result of get_random_words. Leave empty to use 5 random words.")]
        string[]? words = null,
        [Description("Optional extra condition the idea must follow, in plain words. Example: \"Only software products\". At most 300 characters. Leave empty for no extra condition.")]
        string? condition = null,
        CancellationToken ct = default)
    {
        if (!IdeaCondition.IsValid(condition))
            throw new McpException(IdeaCondition.TooLongMessage(condition));

        var usedCondition = IdeaCondition.Normalize(condition);

        IReadOnlyList<string> usedWords = (words ?? [])
            .Where(w => !string.IsNullOrWhiteSpace(w))
            .Select(w => w.Trim())
            .ToArray();

        if (usedWords.Count == 0)
            usedWords = await dictionary.GetRandomWordsAsync(DefaultWordCount, WordTypes.All, ct);

        if (usedWords.Count == 0)
            throw new McpException("The dictionary returned no words, so no idea can be generated.");

        string idea;
        try
        {
            idea = await generator.GenerateAsync(usedWords, usedCondition, ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            // McpException makes the SDK return a tool error (isError: true) with this message,
            // so the agent sees what went wrong and the session stays alive.
            throw new McpException($"Could not generate a startup idea: {ex.Message}", ex);
        }

        return new StartupIdeaResult(usedWords, idea, usedCondition);
    }
}

/// <summary>Result of the get_random_words tool.</summary>
public sealed record RandomWordsResult(IReadOnlyList<string> Words);

/// <summary>Result of the generate_startup_idea tool. <see cref="Condition"/> is null when no extra condition was used.</summary>
public sealed record StartupIdeaResult(IReadOnlyList<string> Words, string Idea, string? Condition = null);
