namespace Application.IdeaGeneration.Cli;

/// <summary>
/// Cuts long process output down to its last part, for error messages.
/// </summary>
public static class OutputTail
{
    public const int DefaultMaxLength = 2000;

    public static string Of(string? text, int maxLength = DefaultMaxLength)
    {
        if (string.IsNullOrWhiteSpace(text))
            return "(empty)";

        var trimmed = text.Trim();
        return trimmed.Length <= maxLength
            ? trimmed
            : "..." + trimmed[^maxLength..];
    }
}
