namespace Application.Dictionary;

/// <summary>
/// Placeholder implementation. Replace with a real dictionary provider when ready.
/// </summary>
public sealed class StubDictionaryService : IDictionaryService
{
    private static readonly string[] Nouns =
        ["rocket", "platform", "cloud", "market", "builder", "engine", "network", "portal", "hub", "stream"];

    private static readonly string[] Verbs =
        ["scale", "track", "boost", "connect", "automate", "grow", "launch", "optimize", "transform", "deploy"];

    private static readonly string[] Adjectives =
        ["smart", "fast", "micro", "digital", "global", "mobile", "open", "secure", "lean", "instant"];

    public Task<IReadOnlyList<string>> GetRandomWordsAsync(int count, WordTypes types, CancellationToken ct = default)
    {
        var pool = BuildPool(types);

        if (pool.Length < count)
            count = pool.Length;

        var result = pool.OrderBy(_ => Random.Shared.Next()).Take(count).ToArray();
        return Task.FromResult<IReadOnlyList<string>>(result);
    }

    private static string[] BuildPool(WordTypes types)
    {
        var lists = new List<string[]>();
        if (types.HasFlag(WordTypes.Noun))      lists.Add(Nouns);
        if (types.HasFlag(WordTypes.Verb))      lists.Add(Verbs);
        if (types.HasFlag(WordTypes.Adjective)) lists.Add(Adjectives);
        return lists.Count == 0 ? [] : lists.SelectMany(x => x).Distinct().ToArray();
    }
}
