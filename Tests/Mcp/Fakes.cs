using Application.Dictionary;
using Application.IdeaGeneration;

namespace Tests.Mcp;

internal sealed class FakeDictionaryService(params string[] words) : IDictionaryService
{
    public List<(int Count, WordTypes Types)> Calls { get; } = [];

    public Task<IReadOnlyList<string>> GetRandomWordsAsync(int count, WordTypes types, CancellationToken ct = default)
    {
        Calls.Add((count, types));
        return Task.FromResult<IReadOnlyList<string>>(words.Take(count).ToArray());
    }
}

internal sealed class FakeIdeaGenerator(Func<IReadOnlyList<string>, CancellationToken, Task<string>> generate)
    : IStartupIdeaGenerator
{
    public List<IReadOnlyList<string>> Calls { get; } = [];

    /// <summary>The condition of each call, in the same order as <see cref="Calls"/>.</summary>
    public List<string?> Conditions { get; } = [];

    public FakeIdeaGenerator(string idea) : this((_, _) => Task.FromResult(idea))
    {
    }

    public Task<string> GenerateAsync(IReadOnlyList<string> words, string? condition = null, CancellationToken ct = default)
    {
        Calls.Add(words);
        Conditions.Add(condition);
        return generate(words, ct);
    }
}
