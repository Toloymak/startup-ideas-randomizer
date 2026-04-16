namespace Application.IdeaGeneration;

public interface IStartupIdeaGenerator
{
    Task<string> GenerateAsync(IReadOnlyList<string> words, CancellationToken ct = default);
}
