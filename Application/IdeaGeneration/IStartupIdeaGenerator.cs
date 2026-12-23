namespace Application.IdeaGeneration;

public interface IStartupIdeaGenerator
{
    /// <param name="words">Words to build the idea from.</param>
    /// <param name="condition">Optional extra condition the idea must follow. Null or empty means none.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<string> GenerateAsync(IReadOnlyList<string> words, string? condition = null, CancellationToken ct = default);
}
