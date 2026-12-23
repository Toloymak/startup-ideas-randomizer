using Application.IdeaGeneration;
using FluentAssertions;

namespace Tests.IdeaGeneration;

public class IdeaPromptTests
{
    // The prompt text before the extra condition was added. Without a condition it must stay exactly like this.
    private const string PromptWithoutCondition =
        "Invent ONE startup idea inspired by these words: rocket, banana.\n" +
        "Reply with the startup name on the first line, then 2-4 sentences that describe the idea.\n" +
        "Use plain text only: no markdown, no headers, no lists, no preamble, no closing remarks.";

    [Fact]
    public void Prompt_lists_words_and_asks_for_one_plain_text_idea()
    {
        var prompt = IdeaPrompt.Build([" rocket ", "", "banana"]);

        prompt.Should().Contain("rocket, banana.");
        prompt.Should().Contain("ONE startup idea");
        prompt.Should().Contain("2-4 sentences");
        prompt.Should().Contain("no markdown");
        prompt.Should().Contain("no preamble");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Prompt_without_condition_is_unchanged(string? condition)
    {
        var prompt = IdeaPrompt.Build(["rocket", "banana"], condition);

        prompt.Should().Be(PromptWithoutCondition);
    }

    [Fact]
    public void Prompt_with_condition_adds_a_must_follow_line_after_the_words()
    {
        var prompt = IdeaPrompt.Build(["rocket", "banana"], "  Only software products ");

        prompt.Should().Be(
            "Invent ONE startup idea inspired by these words: rocket, banana.\n" +
            "The idea MUST follow this extra condition from the user: \"Only software products\".\n" +
            "Reply with the startup name on the first line, then 2-4 sentences that describe the idea.\n" +
            "Use plain text only: no markdown, no headers, no lists, no preamble, no closing remarks.");
    }

    [Fact]
    public void Prompt_keeps_a_multi_line_condition_on_one_line()
    {
        var prompt = IdeaPrompt.Build(["rocket"], "Only B2B\r\n\n  for farmers");

        prompt.Should().Contain("extra condition from the user: \"Only B2B for farmers\".\n");
        prompt.Split('\n').Should().HaveCount(4);
    }
}
