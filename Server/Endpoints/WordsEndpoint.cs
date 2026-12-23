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

    internal static async Task<Results<Ok<WordsResponse>, ProblemHttpResult>> GetWords(
        IDictionaryService dictionary,
        int count = 5,
        string types = "noun,verb,adjective",
        CancellationToken ct = default)
    {
        // The dictionary throws for count <= 0. Check it here so the client gets a 400, not a 500.
        if (count <= 0)
            return TypedResults.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid count",
                detail: "count must be 1 or more.");

        var wordTypes = WordTypesParser.Parse(types);
        var words = await dictionary.GetRandomWordsAsync(count, wordTypes, ct);
        return TypedResults.Ok(new WordsResponse(words));
    }
}
