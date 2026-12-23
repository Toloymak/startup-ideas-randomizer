namespace Shared.Models;

public class HistoryEntry
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required IReadOnlyList<string> Words { get; init; }
    public List<IdeaRecord> Ideas { get; init; } = [];
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
}
