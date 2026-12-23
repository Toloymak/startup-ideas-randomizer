using Application.IdeaGeneration;
using FluentAssertions;

namespace Tests.IdeaGeneration;

public class StubIdeaGeneratorTests
{
    private static readonly string[] Words = ["rocket", "banana", "cloud"];

    [Fact]
    public async Task Without_condition_returns_one_line_idea()
    {
        var idea = await new StubIdeaGenerator().GenerateAsync(Words);

        idea.Should().NotContain("\n");
        idea.Should().NotContain(StubIdeaGenerator.ConditionPrefix);
    }

    [Fact]
    public async Task With_condition_shows_the_trimmed_condition_on_a_second_line()
    {
        var idea = await new StubIdeaGenerator().GenerateAsync(Words, "  Only software products ");

        idea.Split('\n').Should().HaveCount(2)
            .And.HaveElementAt(1, "Extra condition: Only software products");
    }

    [Fact]
    public async Task Blank_condition_is_ignored()
    {
        var idea = await new StubIdeaGenerator().GenerateAsync(Words, "   ");

        idea.Should().NotContain(StubIdeaGenerator.ConditionPrefix);
    }
}
