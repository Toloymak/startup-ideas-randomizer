using Application.Dictionary;
using Microsoft.AspNetCore.Http.HttpResults;
using Shared.Models;

namespace Server.Endpoints;

public class WordsEndpoint : IEndpointDefinition
{
    public static void Define(IEndpointRouteBuilder builder) =>
        builder.MapGet("/api/words", GetWords)
               .WithDescription("Returns N random words from the dictionary");

    private static async Task<Ok<WordsResponse>> GetWords(
        IDictionaryService dictionary,
        int count = 5,
        string types = "noun,verb,adjective",
        CancellationToken ct = default)
    {
        var wordTypes = ParseTypes(types);
        var words = await dictionary.GetRandomWordsAsync(count, wordTypes, ct);
        return TypedResults.Ok(new WordsResponse(words));
    }

    private static WordTypes ParseTypes(string types)
    {
        var result = WordTypes.None;
        foreach (var part in types.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            result |= part.ToLowerInvariant() switch
            {
                "noun"      => WordTypes.Noun,
                "verb"      => WordTypes.Verb,
                "adjective" => WordTypes.Adjective,
                _           => WordTypes.None
            };
        }
        return result == WordTypes.None ? WordTypes.All : result;
    }
}
