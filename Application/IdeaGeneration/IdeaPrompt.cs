namespace Application.IdeaGeneration;

/// <summary>
/// Builds the prompt that asks an AI model for one startup idea.
/// </summary>
public static class IdeaPrompt
{
    public static string Build(IReadOnlyList<string> words)
    {
        var cleanWords = words
            .Select(w => w.Trim())
            .Where(w => w.Length > 0)
            .ToList();

        return
            "Invent ONE startup idea inspired by these words: " + string.Join(", ", cleanWords) + ".\n" +
            "Reply with the startup name on the first line, then 2-4 sentences that describe the idea.\n" +
            "Use plain text only: no markdown, no headers, no lists, no preamble, no closing remarks.";
    }
}
