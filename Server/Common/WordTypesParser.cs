using Application.Dictionary;

namespace Server.Common;

/// <summary>
/// Turns user input like "noun,verb" into <see cref="WordTypes"/> flags.
/// Used by the REST API and the MCP tools, so both treat word types the same way.
/// </summary>
public static class WordTypesParser
{
    /// <summary>
    /// Parses a comma-separated list of word types (noun, verb, adjective).
    /// Case and extra spaces are ignored. Unknown values are skipped.
    /// Returns <see cref="WordTypes.All"/> when nothing valid is given.
    /// </summary>
    public static WordTypes Parse(string? types) =>
        Parse(types?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

    /// <summary>
    /// Parses a list of word types. Each item may also be a comma-separated list.
    /// Returns <see cref="WordTypes.All"/> when nothing valid is given.
    /// </summary>
    public static WordTypes Parse(IEnumerable<string>? types)
    {
        var result = WordTypes.None;
        foreach (var item in types ?? [])
        {
            foreach (var part in item.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                result |= part.ToLowerInvariant() switch
                {
                    "noun"      => WordTypes.Noun,
                    "verb"      => WordTypes.Verb,
                    "adjective" => WordTypes.Adjective,
                    _           => WordTypes.None
                };
            }
        }
        return result == WordTypes.None ? WordTypes.All : result;
    }
}
