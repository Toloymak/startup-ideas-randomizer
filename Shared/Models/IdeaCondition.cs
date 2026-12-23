namespace Shared.Models;

/// <summary>
/// Rules for the optional extra condition a user can add to idea generation,
/// for example "Only software products".
/// </summary>
public static class IdeaCondition
{
    /// <summary>Max length of the condition after trim.</summary>
    public const int MaxLength = 300;

    /// <summary>Returns the trimmed condition, or null when it is null, empty or only spaces.</summary>
    public static string? Normalize(string? condition) =>
        string.IsNullOrWhiteSpace(condition) ? null : condition.Trim();

    /// <summary>True when the trimmed condition is not longer than <see cref="MaxLength"/>.</summary>
    public static bool IsValid(string? condition) =>
        (Normalize(condition)?.Length ?? 0) <= MaxLength;

    /// <summary>Error text for a condition that is too long.</summary>
    public static string TooLongMessage(string? condition) =>
        $"The extra condition must be at most {MaxLength} characters, got {Normalize(condition)?.Length ?? 0}.";
}
