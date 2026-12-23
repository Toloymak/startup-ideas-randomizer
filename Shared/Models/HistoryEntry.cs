namespace Shared.Models;

public class HistoryEntry
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required IReadOnlyList<string> Words { get; init; }

    /// <summary>The extra condition used for the ideas of this entry. Null when none (also for old saved entries).</summary>
    public string? Condition { get; init; }

    public List<IdeaRecord> Ideas { get; init; } = [];
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
}
