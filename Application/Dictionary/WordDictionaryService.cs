using System.Collections.Frozen;
using System.Reflection;

namespace Application.Dictionary;

/// <summary>
/// Gives random English words from word lists embedded in this assembly
/// (see <c>Dictionary/Resources/SOURCES.md</c>).
/// The lists are loaded once in the constructor and never change, so one instance
/// can be shared by all threads (register it as a singleton).
/// </summary>
public sealed class WordDictionaryService : IDictionaryService
{
    /// <summary>The largest number of words one call returns. Bigger requests are clamped to this value.</summary>
    public const int MaxCount = 20;

    internal const string NounsResource = "Application.Dictionary.Resources.nouns.txt";
    internal const string VerbsResource = "Application.Dictionary.Resources.verbs.txt";
    internal const string AdjectivesResource = "Application.Dictionary.Resources.adjectives.txt";

    // One ready word pool for every non-empty combination of word types (index = flags value 1..7).
    private readonly string[][] _pools;

    public WordDictionaryService()
    {
        var assembly = typeof(WordDictionaryService).Assembly;
        Nouns = LoadList(assembly, NounsResource);
        Verbs = LoadList(assembly, VerbsResource);
        Adjectives = LoadList(assembly, AdjectivesResource);

        _pools = new string[(int)WordTypes.All + 1][];
        for (var types = WordTypes.Noun; types <= WordTypes.All; types++)
            _pools[(int)types] = BuildPool(types);
    }

    internal FrozenSet<string> Nouns { get; }
    internal FrozenSet<string> Verbs { get; }
    internal FrozenSet<string> Adjectives { get; }

    /// <summary>
    /// Returns <paramref name="count"/> different random words of the given types.
    /// </summary>
    /// <param name="count">
    /// How many words to return. Must be 1 or more. A value above <see cref="MaxCount"/> (20)
    /// is clamped to <see cref="MaxCount"/> and does not throw. We clamp because
    /// <c>GET /api/words</c> passes <c>count</c> from the query string with no upper check,
    /// and the old stub also returned fewer words instead of failing. The UI asks for 3 to 10.
    /// </param>
    /// <param name="types">
    /// Which word lists to use. Words come from the union of the chosen lists, and a word
    /// that is in two lists can come back only once. <see cref="WordTypes.None"/> means
    /// <see cref="WordTypes.All"/>, the same as in <c>WordsEndpoint.ParseTypes</c>.
    /// </param>
    /// <param name="ct">Checked once before the words are picked.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> is 0 or less.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="ct"/> is cancelled.</exception>
    public Task<IReadOnlyList<string>> GetRandomWordsAsync(int count, WordTypes types, CancellationToken ct = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);
        ct.ThrowIfCancellationRequested();

        var pool = _pools[(int)Normalize(types)];
        var take = Math.Min(Math.Min(count, MaxCount), pool.Length);

        // Pick distinct random indexes. The pools have thousands of words and take is
        // at most 20, so repeats are rare and this loop ends fast.
        var picked = new HashSet<int>(take);
        var result = new string[take];
        var filled = 0;
        while (filled < take)
        {
            var index = Random.Shared.Next(pool.Length);
            if (picked.Add(index))
                result[filled++] = pool[index];
        }

        return Task.FromResult<IReadOnlyList<string>>(result);
    }

    /// <summary>Drops unknown flag bits and turns <see cref="WordTypes.None"/> into <see cref="WordTypes.All"/>.</summary>
    internal static WordTypes Normalize(WordTypes types)
    {
        var known = types & WordTypes.All;
        return known == WordTypes.None ? WordTypes.All : known;
    }

    /// <summary>
    /// Reads one embedded word list: one word per line, empty lines skipped.
    /// Throws <see cref="InvalidOperationException"/> with the resource name if the
    /// resource is missing or has no words.
    /// </summary>
    internal static FrozenSet<string> LoadList(Assembly assembly, string resourceName)
    {
        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException(
                $"Embedded word list '{resourceName}' was not found in assembly '{assembly.GetName().Name}'.");
        return ReadList(stream, resourceName);
    }

    /// <summary>Reads words from <paramref name="stream"/>. <paramref name="resourceName"/> is used in the error message.</summary>
    internal static FrozenSet<string> ReadList(Stream stream, string resourceName)
    {
        using var reader = new StreamReader(stream);

        var words = new HashSet<string>(StringComparer.Ordinal);
        while (reader.ReadLine() is { } line)
        {
            var word = line.Trim();
            if (word.Length > 0)
                words.Add(word);
        }

        if (words.Count == 0)
            throw new InvalidOperationException($"Embedded word list '{resourceName}' is empty.");

        return words.ToFrozenSet(StringComparer.Ordinal);
    }

    private string[] BuildPool(WordTypes types)
    {
        var pool = new HashSet<string>(StringComparer.Ordinal);
        if (types.HasFlag(WordTypes.Noun)) pool.UnionWith(Nouns);
        if (types.HasFlag(WordTypes.Verb)) pool.UnionWith(Verbs);
        if (types.HasFlag(WordTypes.Adjective)) pool.UnionWith(Adjectives);
        return pool.ToArray();
    }
}
