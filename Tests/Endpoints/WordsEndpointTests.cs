using Application.Dictionary;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Server.Endpoints;
using Shared.Models;
using Tests.Mcp;

namespace Tests.Endpoints;

public class WordsEndpointTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public async Task Count_zero_or_less_returns_bad_request_and_does_not_call_dictionary(int count)
    {
        var dictionary = new FakeDictionaryService("rocket", "banana");

        var result = await WordsEndpoint.GetWords(dictionary, count);

        var problem = result.Result.Should().BeOfType<ProblemHttpResult>().Subject;
        problem.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        problem.ProblemDetails.Detail.Should().Be("count must be 1 or more.");
        dictionary.Calls.Should().BeEmpty();
    }

    [Fact]
    public async Task Positive_count_returns_words_of_parsed_types()
    {
        var dictionary = new FakeDictionaryService("rocket", "banana", "cloud");

        var result = await WordsEndpoint.GetWords(dictionary, 2, "adjective");

        var ok = result.Result.Should().BeOfType<Ok<WordsResponse>>().Subject;
        ok.Value!.Words.Should().Equal("rocket", "banana");
        dictionary.Calls.Should().Equal((2, WordTypes.Adjective));
    }
}
