using Application.Dictionary;
using Microsoft.AspNetCore.Http.HttpResults;
using Server.Common;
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
        var wordTypes = WordTypesParser.Parse(types);
        var words = await dictionary.GetRandomWordsAsync(count, wordTypes, ct);
        return TypedResults.Ok(new WordsResponse(words));
    }
}
