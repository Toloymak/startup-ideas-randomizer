using Application;
using Application.IdeaGeneration;
using Application.IdeaGeneration.Cli;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Tests.IdeaGeneration;

public class ApplicationCompositionRootTests
{
    private static ServiceProvider Build(Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        return new ServiceCollection().AddApplication(configuration).BuildServiceProvider();
    }

    private static IStartupIdeaGenerator Resolve(ServiceProvider provider) =>
        provider.CreateScope().ServiceProvider.GetRequiredService<IStartupIdeaGenerator>();

    [Fact]
    public void No_config_section_selects_stub()
    {
        using var provider = Build(new());

        Resolve(provider).Should().BeOfType<StubIdeaGenerator>();
    }

    [Theory]
    [InlineData("Stub", typeof(StubIdeaGenerator))]
    [InlineData("ClaudeCli", typeof(ClaudeCliIdeaGenerator))]
    [InlineData("CodexCli", typeof(CodexCliIdeaGenerator))]
    public void Provider_setting_selects_generator(string providerName, Type expected)
    {
        using var provider = Build(new() { ["IdeaGeneration:Provider"] = providerName });

        Resolve(provider).Should().BeOfType(expected);
    }

    [Fact]
    public void Options_are_bound_from_config()
    {
        using var provider = Build(new()
        {
            ["IdeaGeneration:Provider"] = "CodexCli",
            ["IdeaGeneration:TimeoutSeconds"] = "30",
            ["IdeaGeneration:CodexCli:Executable"] = "/usr/local/bin/codex",
            ["IdeaGeneration:CodexCli:Model"] = "gpt-x",
            ["IdeaGeneration:CodexCli:ExtraArgs:0"] = "--oss",
        });

        var options = provider.GetRequiredService<IOptions<IdeaGeneratorOptions>>().Value;

        options.TimeoutSeconds.Should().Be(30);
        options.CodexCli.Executable.Should().Be("/usr/local/bin/codex");
        options.CodexCli.Model.Should().Be("gpt-x");
        options.CodexCli.ExtraArgs.Should().Equal("--oss");
        options.ClaudeCli.Executable.Should().Be("claude");
    }

    [Fact]
    public async Task Unknown_provider_fails_start_validation_with_clear_message()
    {
        using var provider = Build(new() { ["IdeaGeneration:Provider"] = "OpenAi" });

        var act = () => provider.GetRequiredService<IAsyncStartupValidator>().ValidateAsync(CancellationToken.None);

        await act.Should().ThrowAsync<OptionsValidationException>()
            .WithMessage("*IdeaGeneration:Provider has unknown value 'OpenAi'*Stub, ClaudeCli, CodexCli*");
    }

    [Fact]
    public void Unknown_provider_also_fails_when_generator_is_resolved()
    {
        using var provider = Build(new() { ["IdeaGeneration:Provider"] = "claude" });

        var act = () => Resolve(provider);

        act.Should().Throw<OptionsValidationException>().WithMessage("*unknown value 'claude'*");
    }

    [Fact]
    public async Task Non_positive_timeout_fails_validation()
    {
        using var provider = Build(new() { ["IdeaGeneration:TimeoutSeconds"] = "0" });

        var act = () => provider.GetRequiredService<IAsyncStartupValidator>().ValidateAsync(CancellationToken.None);

        await act.Should().ThrowAsync<OptionsValidationException>().WithMessage("*TimeoutSeconds must be greater than 0*");
    }

    [Fact]
    public async Task Empty_executable_for_selected_provider_fails_validation()
    {
        using var provider = Build(new()
        {
            ["IdeaGeneration:Provider"] = "ClaudeCli",
            ["IdeaGeneration:ClaudeCli:Executable"] = "",
        });

        var act = () => provider.GetRequiredService<IAsyncStartupValidator>().ValidateAsync(CancellationToken.None);

        await act.Should().ThrowAsync<OptionsValidationException>().WithMessage("*ClaudeCli:Executable must not be empty*");
    }

    [Fact]
    public async Task Valid_config_passes_start_validation()
    {
        using var provider = Build(new() { ["IdeaGeneration:Provider"] = "ClaudeCli" });

        var act = () => provider.GetRequiredService<IAsyncStartupValidator>().ValidateAsync(CancellationToken.None);

        await act.Should().NotThrowAsync();
    }
}
