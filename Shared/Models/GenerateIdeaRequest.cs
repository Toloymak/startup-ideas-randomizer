namespace Shared.Models;

/// <param name="Words">Words to build the idea from.</param>
/// <param name="Condition">
/// Optional extra condition the idea must follow, for example "Only software products".
/// At most <see cref="IdeaCondition.MaxLength"/> characters after trim.
/// </param>
public record GenerateIdeaRequest(IReadOnlyList<string> Words, string? Condition = null);
