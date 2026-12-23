using Application.IdeaGeneration;
using Application.IdeaGeneration.Cli;
using FluentAssertions;

namespace Tests.IdeaGeneration;

public class CliIdeaGeneratorTests
{
    private static readonly string[] Words = ["rocket", "banana", "cloud"];

    private static IdeaGeneratorOptions Options(
        string? model = null,
        List<string>? extraArgs = null,
        string claudeExe = "claude",
        string codexExe = "codex") => new()
    {
        TimeoutSeconds = 42,
        ClaudeCli = new CliProviderOptions { Executable = claudeExe, Model = model, ExtraArgs = extraArgs ?? [] },
        CodexCli = new CliProviderOptions { Executable = codexExe, Model = model, ExtraArgs = extraArgs ?? [] },
    };

    private static ClaudeCliIdeaGenerator Claude(ICliProcessRunner runner, IdeaGeneratorOptions options) =>
        new(runner, Microsoft.Extensions.Options.Options.Create(options));

    private static CodexCliIdeaGenerator Codex(ICliProcessRunner runner, IdeaGeneratorOptions options) =>
        new(runner, Microsoft.Extensions.Options.Options.Create(options));

    private static FakeCliProcessRunner Success(string stdout = "Idea") => new(new CliProcessResult(0, stdout, ""));

    [Fact]
    public async Task Claude_uses_configured_executable_and_safe_args_without_model()
    {
        var runner = Success();

        await Claude(runner, Options(claudeExe: "/opt/bin/claude")).GenerateAsync(Words);

        runner.LastRequest!.FileName.Should().Be("/opt/bin/claude");
        runner.LastRequest.Arguments.Should().Equal(
            "-p",
            "--output-format", "text",
            "--safe-mode",
            "--tools", "",
            "--strict-mcp-config",
            "--mcp-config", """{"mcpServers":{}}""",
            "--permission-mode", "dontAsk",
            "--no-session-persistence",
            "--disable-slash-commands");
    }

    [Fact]
    public async Task Claude_adds_model_flag_when_set_and_appends_extra_args_last()
    {
        var runner = Success();

        await Claude(runner, Options(model: "sonnet", extraArgs: ["--effort", "low"])).GenerateAsync(Words);

        var args = runner.LastRequest!.Arguments;
        args.Should().ContainInConsecutiveOrder("--model", "sonnet");
        args.TakeLast(2).Should().Equal("--effort", "low");
    }

    [Fact]
    public async Task Codex_uses_configured_executable_and_read_only_args_without_model()
    {
        var runner = Success();

        await Codex(runner, Options(codexExe: "/opt/bin/codex")).GenerateAsync(Words);

        var request = runner.LastRequest!;
        request.FileName.Should().Be("/opt/bin/codex");
        request.Arguments.Should().Equal(
            "exec",
            "--sandbox", "read-only",
            "--skip-git-repo-check",
            "--ephemeral",
            "--ignore-user-config",
            "--ignore-rules",
            "--color", "never",
            "--cd", request.WorkingDirectory,
            "-");
    }

    [Fact]
    public async Task Codex_adds_model_flag_when_set_and_puts_extra_args_before_stdin_marker()
    {
        var runner = Success();

        await Codex(runner, Options(model: "gpt-x", extraArgs: ["--oss"])).GenerateAsync(Words);

        var args = runner.LastRequest!.Arguments;
        args.Should().ContainInConsecutiveOrder("--model", "gpt-x");
        args.TakeLast(2).Should().Equal("--oss", "-");
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Model_flag_is_not_added_when_model_is_blank(string model)
    {
        var claudeRunner = Success();
        var codexRunner = Success();

        await Claude(claudeRunner, Options(model: model)).GenerateAsync(Words);
        await Codex(codexRunner, Options(model: model)).GenerateAsync(Words);

        claudeRunner.LastRequest!.Arguments.Should().NotContain("--model");
        codexRunner.LastRequest!.Arguments.Should().NotContain("--model");
    }

    [Fact]
    public async Task Prompt_is_sent_on_stdin_and_contains_all_words()
    {
        var runner = Success();

        await Claude(runner, Options()).GenerateAsync(Words);

        var request = runner.LastRequest!;
        request.StandardInput.Should().Contain("rocket, banana, cloud");
        request.Arguments.Should().NotContain(a => a.Contains("rocket"));
    }

    [Fact]
    public async Task Claude_session_env_vars_are_removed_from_child()
    {
        var runner = Success();

        await Claude(runner, Options()).GenerateAsync(Words);

        runner.LastRequest!.EnvironmentVariablesToRemove.Should().Contain(
            new[] { "CLAUDECODE", "CLAUDE_CODE_ENTRYPOINT", "CLAUDE_CODE_SSE_PORT", "CLAUDE_CODE_SESSION_ID" });
        runner.LastRequest.EnvironmentVariablesToRemove.Should().NotContain("CLAUDE_CONFIG_DIR");
    }

    [Fact]
    public async Task Codex_child_also_gets_claude_env_vars_removed()
    {
        var runner = Success();

        await Codex(runner, Options()).GenerateAsync(Words);

        runner.LastRequest!.EnvironmentVariablesToRemove.Should().Contain("CLAUDECODE");
    }

    [Fact]
    public async Task Runs_in_a_temp_directory_that_is_removed_afterwards()
    {
        var runner = Success();

        await Claude(runner, Options()).GenerateAsync(Words);

        var workingDirectory = runner.LastRequest!.WorkingDirectory;
        runner.WorkingDirectoryExistedDuringRun.Should().BeTrue();
        workingDirectory.Should().StartWith(Path.GetTempPath().TrimEnd(Path.DirectorySeparatorChar));
        workingDirectory.Should().NotStartWith(Directory.GetCurrentDirectory());
        Directory.Exists(workingDirectory).Should().BeFalse();
    }

    [Fact]
    public async Task Timeout_comes_from_options()
    {
        var runner = Success();

        await Codex(runner, Options()).GenerateAsync(Words);

        runner.LastRequest!.Timeout.Should().Be(TimeSpan.FromSeconds(42));
    }

    [Fact]
    public async Task Output_is_trimmed()
    {
        var runner = Success("\n\n  RocketBanana\nA cloud fruit delivery.  \n");

        var idea = await Claude(runner, Options()).GenerateAsync(Words);

        idea.Should().Be("RocketBanana\nA cloud fruit delivery.");
    }

    [Fact]
    public async Task Non_zero_exit_throws_with_exit_code_and_stderr()
    {
        var runner = new FakeCliProcessRunner(new CliProcessResult(2, "", "Error: not logged in"));

        var act = () => Claude(runner, Options()).GenerateAsync(Words);

        var ex = await act.Should().ThrowAsync<CliIdeaGenerationException>();
        ex.Which.Message.Should().Contain("claude CLI").And.Contain("exit code 2").And.Contain("Error: not logged in");
    }

    [Fact]
    public async Task Long_stderr_is_cut_to_its_tail()
    {
        var stderr = new string('a', 5000) + "LAST LINE";
        var runner = new FakeCliProcessRunner(new CliProcessResult(1, "", stderr));

        var act = () => Codex(runner, Options()).GenerateAsync(Words);

        var ex = await act.Should().ThrowAsync<CliIdeaGenerationException>();
        ex.Which.Message.Should().Contain("LAST LINE");
        ex.Which.Message.Length.Should().BeLessThan(2300);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  \n\t ")]
    public async Task Empty_output_throws_with_stderr(string stdout)
    {
        var runner = new FakeCliProcessRunner(new CliProcessResult(0, stdout, "some warning"));

        var act = () => Codex(runner, Options()).GenerateAsync(Words);

        var ex = await act.Should().ThrowAsync<CliIdeaGenerationException>();
        ex.Which.Message.Should().Contain("codex CLI").And.Contain("empty output").And.Contain("some warning");
    }

    [Fact]
    public async Task Timeout_throws_clear_exception_and_temp_directory_is_removed()
    {
        var runner = new FakeCliProcessRunner(_ => throw new TimeoutException("'claude' did not finish. Stderr: slow"));

        var act = () => Claude(runner, Options()).GenerateAsync(Words);

        var ex = await act.Should().ThrowAsync<CliIdeaGenerationException>();
        ex.Which.Message.Should().Contain("timed out after 42 s").And.Contain("Stderr: slow");
        ex.Which.InnerException.Should().BeOfType<TimeoutException>();
        Directory.Exists(runner.LastRequest!.WorkingDirectory).Should().BeFalse();
    }

    [Fact]
    public async Task Cancellation_is_not_wrapped()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var runner = new FakeCliProcessRunner(_ => throw new OperationCanceledException(cts.Token));

        var act = () => Claude(runner, Options()).GenerateAsync(Words, ct: cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task Prompt_on_stdin_includes_the_condition()
    {
        var claudeRunner = Success();
        var codexRunner = Success();

        await Claude(claudeRunner, Options()).GenerateAsync(Words, "Only software products");
        await Codex(codexRunner, Options()).GenerateAsync(Words, "Only software products");

        var expected = IdeaPrompt.Build(Words, "Only software products");
        claudeRunner.LastRequest!.StandardInput.Should().Be(expected);
        codexRunner.LastRequest!.StandardInput.Should().Be(expected);
    }
}
