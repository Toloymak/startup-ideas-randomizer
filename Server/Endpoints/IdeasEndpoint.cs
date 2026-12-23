using Application.IdeaGeneration;
using Microsoft.AspNetCore.Http.HttpResults;
using Shared.Models;

namespace Server.Endpoints;

public class IdeasEndpoint : IEndpointDefinition
{
    public static void Define(IEndpointRouteBuilder builder) =>
        builder.MapPost("/api/ideas/generate", GenerateIdea)
               .WithDescription("Generates a startup idea from the provided words");

    private static async Task<Results<Ok<GenerateIdeaResponse>, BadRequest<GenerateIdeaResponse>>> GenerateIdea(
        GenerateIdeaRequest request,
        IStartupIdeaGenerator generator,
        CancellationToken ct)
    {
        if (request.Words is not { Count: > 0 })
            return TypedResults.BadRequest(new GenerateIdeaResponse(null, "At least one word is required."));

        try
        {
            var idea = await generator.GenerateAsync(request.Words, ct);
            return TypedResults.Ok(new GenerateIdeaResponse(idea, null));
        }
        catch (Exception ex)
        {
            return TypedResults.BadRequest(new GenerateIdeaResponse(null, ex.Message));
        }
    }
}
