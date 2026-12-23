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
        public Task<string> GenerateAsync(IReadOnlyList<string> words, string? condition = null, CancellationToken ct = default) =>
            Task.FromException<string>(exception);
    }

    private sealed class RecordingGenerator : IStartupIdeaGenerator
    {
        public List<(IReadOnlyList<string> Words, string? Condition)> Calls { get; } = [];

        public Task<string> GenerateAsync(IReadOnlyList<string> words, string? condition = null, CancellationToken ct = default)
        {
            Calls.Add((words, condition));
            return Task.FromResult("Idea");
        }
    }

    [Fact]
    public async Task Passes_trimmed_condition_to_generator()
    {
        var generator = new RecordingGenerator();
        var request = Request with { Condition = "  Only software products " };

        var result = await IdeasEndpoint.GenerateIdea(request, generator, CancellationToken.None);

        result.Result.Should().BeOfType<Ok<GenerateIdeaResponse>>().Which.Value!.Idea.Should().Be("Idea");
        generator.Calls.Should().ContainSingle().Which.Condition.Should().Be("Only software products");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Passes_null_condition_when_none_is_given(string? condition)
    {
        var generator = new RecordingGenerator();

        await IdeasEndpoint.GenerateIdea(Request with { Condition = condition }, generator, CancellationToken.None);

        generator.Calls.Should().ContainSingle().Which.Condition.Should().BeNull();
    }

    [Fact]
    public async Task Accepts_condition_of_max_length_after_trim()
    {
        var generator = new RecordingGenerator();
        var request = Request with { Condition = "  " + new string('a', IdeaCondition.MaxLength) + "  " };

        var result = await IdeasEndpoint.GenerateIdea(request, generator, CancellationToken.None);

        result.Result.Should().BeOfType<Ok<GenerateIdeaResponse>>();
        generator.Calls.Should().ContainSingle().Which.Condition.Should().HaveLength(IdeaCondition.MaxLength);
    }

    [Fact]
    public async Task Too_long_condition_returns_bad_request_and_does_not_call_generator()
    {
        var generator = new RecordingGenerator();
        var request = Request with { Condition = new string('a', IdeaCondition.MaxLength + 1) };

        var result = await IdeasEndpoint.GenerateIdea(request, generator, CancellationToken.None);

        var badRequest = result.Result.Should().BeOfType<BadRequest<GenerateIdeaResponse>>().Subject;
        badRequest.Value!.Idea.Should().BeNull();
        badRequest.Value.Error.Should().StartWith("The extra condition must be at most 300 characters");
        generator.Calls.Should().BeEmpty();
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
