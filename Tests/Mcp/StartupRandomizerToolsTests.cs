using Application.Dictionary;
using FluentAssertions;
using ModelContextProtocol;
using Server.Mcp;
using Shared.Models;

namespace Tests.Mcp;

public class StartupRandomizerToolsTests
{
    private static readonly string[] SevenWords = ["rocket", "cloud", "scale", "smart", "hub", "boost", "lean"];

    [Fact]
    public async Task GetRandomWords_uses_5_words_and_all_types_by_default()
    {
        var dictionary = new FakeDictionaryService(SevenWords);
        var tools = new StartupRandomizerTools(dictionary, new FakeIdeaGenerator("idea"));

        var result = await tools.GetRandomWordsAsync();

        dictionary.Calls.Should().ContainSingle().Which.Should().Be((5, WordTypes.All));
        result.Words.Should().Equal("rocket", "cloud", "scale", "smart", "hub");
    }

    [Fact]
    public async Task GetRandomWords_passes_count_and_types_filter_to_dictionary()
    {
        var dictionary = new FakeDictionaryService(SevenWords);
        var tools = new StartupRandomizerTools(dictionary, new FakeIdeaGenerator("idea"));

        var result = await tools.GetRandomWordsAsync(3, ["Noun", " verb "]);

        dictionary.Calls.Should().ContainSingle().Which.Should().Be((3, WordTypes.Noun | WordTypes.Verb));
        result.Words.Should().HaveCount(3);
    }

    [Fact]
    public async Task GetRandomWords_accepts_comma_separated_types()
    {
        var dictionary = new FakeDictionaryService(SevenWords);
        var tools = new StartupRandomizerTools(dictionary, new FakeIdeaGenerator("idea"));

        await tools.GetRandomWordsAsync(2, ["adjective,noun"]);

        dictionary.Calls.Should().ContainSingle().Which.Types.Should().Be(WordTypes.Adjective | WordTypes.Noun);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(21)]
    [InlineData(-3)]
    public async Task GetRandomWords_rejects_count_out_of_range_with_tool_error(int count)
    {
        var dictionary = new FakeDictionaryService(SevenWords);
        var tools = new StartupRandomizerTools(dictionary, new FakeIdeaGenerator("idea"));

        var act = () => tools.GetRandomWordsAsync(count);

        await act.Should().ThrowAsync<McpException>().WithMessage("count must be between 1 and 20*");
        dictionary.Calls.Should().BeEmpty();
    }

    public static TheoryData<string[]?> NoWords => new() { null, Array.Empty<string>(), new[] { "", "  " } };

    [Theory]
    [MemberData(nameof(NoWords))]
    public async Task GenerateStartupIdea_uses_5_random_words_when_no_words_given(string[]? words)
    {
        var dictionary = new FakeDictionaryService(SevenWords);
        var generator = new FakeIdeaGenerator("A great idea");
        var tools = new StartupRandomizerTools(dictionary, generator);

        var result = await tools.GenerateStartupIdeaAsync(words);

        dictionary.Calls.Should().ContainSingle().Which.Should().Be((5, WordTypes.All));
        var expectedWords = SevenWords.Take(5).ToArray();
        generator.Calls.Should().ContainSingle().Which.Should().Equal(expectedWords);
        result.Words.Should().Equal(expectedWords);
        result.Idea.Should().Be("A great idea");
    }

    [Fact]
    public async Task GenerateStartupIdea_uses_given_words_without_calling_dictionary()
    {
        var dictionary = new FakeDictionaryService(SevenWords);
        var generator = new FakeIdeaGenerator("Idea from given words");
        var tools = new StartupRandomizerTools(dictionary, generator);

        var result = await tools.GenerateStartupIdeaAsync([" coffee ", "", "drone"]);

        dictionary.Calls.Should().BeEmpty();
        generator.Calls.Should().ContainSingle().Which.Should().Equal("coffee", "drone");
        result.Words.Should().Equal("coffee", "drone");
        result.Idea.Should().Be("Idea from given words");
    }

    [Fact]
    public async Task GenerateStartupIdea_turns_generator_exception_into_tool_error()
    {
        var generator = new FakeIdeaGenerator((_, _) => throw new InvalidOperationException("provider is down"));
        var tools = new StartupRandomizerTools(new FakeDictionaryService(SevenWords), generator);

        var act = () => tools.GenerateStartupIdeaAsync(["coffee"]);

        var error = await act.Should().ThrowAsync<McpException>()
            .WithMessage("Could not generate a startup idea: provider is down");
        error.Which.InnerException.Should().BeOfType<InvalidOperationException>();
    }

    [Fact]
    public async Task GenerateStartupIdea_passes_cancellation_token_and_does_not_wrap_cancellation()
    {
        using var cts = new CancellationTokenSource();
        CancellationToken seen = default;
        var generator = new FakeIdeaGenerator(async (_, ct) =>
        {
            seen = ct;
            await cts.CancelAsync();
            ct.ThrowIfCancellationRequested();
            return "never";
        });
        var tools = new StartupRandomizerTools(new FakeDictionaryService(SevenWords), generator);

        var act = () => tools.GenerateStartupIdeaAsync(["coffee"], ct: cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        seen.Should().Be(cts.Token);
    }

    [Fact]
    public async Task GenerateStartupIdea_passes_trimmed_condition_and_returns_it()
    {
        var generator = new FakeIdeaGenerator("Idea");
        var tools = new StartupRandomizerTools(new FakeDictionaryService(SevenWords), generator);

        var result = await tools.GenerateStartupIdeaAsync(["coffee"], "  Only software products ");

        generator.Conditions.Should().ContainSingle().Which.Should().Be("Only software products");
        result.Condition.Should().Be("Only software products");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task GenerateStartupIdea_without_condition_passes_null(string? condition)
    {
        var generator = new FakeIdeaGenerator("Idea");
        var tools = new StartupRandomizerTools(new FakeDictionaryService(SevenWords), generator);

        var result = await tools.GenerateStartupIdeaAsync(["coffee"], condition);

        generator.Conditions.Should().ContainSingle().Which.Should().BeNull();
        result.Condition.Should().BeNull();
    }

    [Fact]
    public async Task GenerateStartupIdea_accepts_condition_of_max_length()
    {
        var generator = new FakeIdeaGenerator("Idea");
        var tools = new StartupRandomizerTools(new FakeDictionaryService(SevenWords), generator);
        var condition = " " + new string('a', IdeaCondition.MaxLength) + " ";

        var result = await tools.GenerateStartupIdeaAsync(["coffee"], condition);

        result.Condition.Should().HaveLength(IdeaCondition.MaxLength);
    }

    [Fact]
    public async Task GenerateStartupIdea_rejects_too_long_condition_with_tool_error()
    {
        var dictionary = new FakeDictionaryService(SevenWords);
        var generator = new FakeIdeaGenerator("Idea");
        var tools = new StartupRandomizerTools(dictionary, generator);

        var act = () => tools.GenerateStartupIdeaAsync(null, new string('a', IdeaCondition.MaxLength + 1));

        await act.Should().ThrowAsync<McpException>().WithMessage("The extra condition must be at most 300 characters*");
        dictionary.Calls.Should().BeEmpty();
        generator.Calls.Should().BeEmpty();
    }
}
