using Shared.Models;

namespace Application.IdeaGeneration;

/// <summary>
/// Builds the prompt that asks an AI model for one startup idea.
/// </summary>
public static class IdeaPrompt
{
    private static readonly char[] LineBreaks = ['\r', '\n'];

    public static string Build(IReadOnlyList<string> words, string? condition = null)
    {
        var cleanWords = words
            .Select(w => w.Trim())
            .Where(w => w.Length > 0)
            .ToList();

        return
            "Invent ONE startup idea inspired by these words: " + string.Join(", ", cleanWords) + ".\n" +
            ConditionLine(condition) +
            "Reply with the startup name on the first line, then 2-4 sentences that describe the idea.\n" +
            "Use plain text only: no markdown, no headers, no lists, no preamble, no closing remarks.";
    }

    // Empty when there is no condition, so the prompt stays the same as without this feature.
    private static string ConditionLine(string? condition)
    {
        var clean = IdeaCondition.Normalize(condition);
        if (clean is null)
            return string.Empty;

        // Keep the condition on one line, so it cannot break the structure of the prompt.
        var oneLine = string.Join(' ', clean.Split(LineBreaks, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        return "The idea MUST follow this extra condition from the user: \"" + oneLine + "\".\n";
    }
}
