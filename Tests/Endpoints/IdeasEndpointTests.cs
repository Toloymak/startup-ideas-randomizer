using Application.IdeaGeneration;
using FluentAssertions;
using Microsoft.AspNetCore.Http.HttpResults;
using Server.Endpoints;
using Shared.Models;

namespace Tests.Endpoints;

public class IdeasEndpointTests
{
    private static readonly GenerateIdeaRequest Request = new(["rocket", "banana", "cloud"]);

    private sealed class ThrowingGenerator(Exception exception) : IStartupIdeaGenerator
    {
        public Task<string> GenerateAsync(IReadOnlyList<string> words, CancellationToken ct = default) =>
            Task.FromException<string>(exception);
    }

    [Fact]
    public async Task Cancelled_request_lets_OperationCanceledException_propagate()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var generator = new ThrowingGenerator(new OperationCanceledException(cts.Token));

        var act = () => IdeasEndpoint.GenerateIdea(Request, generator, cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task OperationCanceledException_without_request_cancellation_returns_bad_request()
    {
        var generator = new ThrowingGenerator(new OperationCanceledException("inner cancel"));

        var result = await IdeasEndpoint.GenerateIdea(Request, generator, CancellationToken.None);

        var badRequest = result.Result.Should().BeOfType<BadRequest<GenerateIdeaResponse>>().Subject;
        badRequest.Value!.Error.Should().Be("inner cancel");
    }

    [Fact]
    public async Task Generator_timeout_returns_bad_request_with_error()
    {
        var generator = new ThrowingGenerator(new TimeoutException("'claude' did not finish."));

        var result = await IdeasEndpoint.GenerateIdea(Request, generator, CancellationToken.None);

        var badRequest = result.Result.Should().BeOfType<BadRequest<GenerateIdeaResponse>>().Subject;
        badRequest.Value!.Idea.Should().BeNull();
        badRequest.Value.Error.Should().Be("'claude' did not finish.");
    }
}
