using Application.IdeaGeneration;
using FluentAssertions;

namespace Tests.IdeaGeneration;

public class IdeaPromptTests
{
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
}
