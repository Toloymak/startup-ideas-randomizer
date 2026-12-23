using System.Diagnostics;
using Application.IdeaGeneration.Cli;
using FluentAssertions;

namespace Tests.IdeaGeneration;

/// <summary>
/// Runs real short-lived processes through /bin/sh (macOS and Linux).
/// </summary>
public class ProcessCliRunnerTests
{
    private readonly ProcessCliRunner _runner = new();

    private static CliProcessRequest Shell(
        string script,
        string? stdin = null,
        TimeSpan? timeout = null,
        IReadOnlyCollection<string>? removeEnv = null) =>
        new(
            FileName: "/bin/sh",
            Arguments: ["-c", script],
            StandardInput: stdin,
            WorkingDirectory: Path.GetTempPath(),
            EnvironmentVariablesToRemove: removeEnv ?? [],
            Timeout: timeout ?? TimeSpan.FromSeconds(10));

    [Fact]
    public async Task Returns_exit_code_stdout_and_stderr()
    {
        var result = await _runner.RunAsync(Shell("echo out; echo err >&2; exit 3"));

        result.ExitCode.Should().Be(3);
        result.StandardOutput.Should().Be("out\n");
        result.StandardError.Should().Be("err\n");
    }

    [Fact]
    public async Task Writes_stdin_to_the_process()
    {
        var result = await _runner.RunAsync(Shell("cat", stdin: "hello from stdin"));

        result.StandardOutput.Should().Be("hello from stdin");
    }

    [Fact]
    public async Task Passes_each_argument_as_is_without_shell_splitting()
    {
        var request = Shell("") with
        {
            Arguments = ["-c", "printf '[%s]' \"$@\"", "sh", "two words", "", "it's \"quoted\""],
        };

        var result = await _runner.RunAsync(request);

        result.StandardOutput.Should().Be("[two words][][it's \"quoted\"]");
    }

    [Fact]
    public async Task Removes_listed_environment_variables()
    {
        var name = "STARTUP_RANDOMIZER_TEST_" + Guid.NewGuid().ToString("N");
        Environment.SetEnvironmentVariable(name, "parent-value");
        try
        {
            var kept = await _runner.RunAsync(Shell($"printf '%s' \"${name}\""));
            var removed = await _runner.RunAsync(Shell($"printf '%s' \"${{{name}-unset}}\"", removeEnv: [name]));

            kept.StandardOutput.Should().Be("parent-value");
            removed.StandardOutput.Should().Be("unset");
        }
        finally
        {
            Environment.SetEnvironmentVariable(name, null);
        }
    }

    [Fact]
    public async Task Missing_executable_throws_clear_exception()
    {
        var request = Shell("") with { FileName = "/no/such/cli-" + Guid.NewGuid().ToString("N") };

        var act = () => _runner.RunAsync(request);

        (await act.Should().ThrowAsync<CliIdeaGenerationException>())
            .Which.Message.Should().Contain("Could not start").And.Contain("PATH");
    }

    [Fact]
    public async Task Timeout_kills_process_tree_and_throws_with_stderr()
    {
        var marker = UniqueSleepSeconds();
        var stopwatch = Stopwatch.StartNew();

        var act = () => _runner.RunAsync(
            Shell($"echo starting >&2; sleep {marker} & wait", timeout: TimeSpan.FromMilliseconds(500)));

        (await act.Should().ThrowAsync<TimeoutException>())
            .Which.Message.Should().Contain("did not finish").And.Contain("starting");
        stopwatch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(10));
        await AssertNoProcessWithArgumentAsync(marker);
    }

    [Fact]
    public async Task Cancellation_kills_process_tree_and_throws_operation_cancelled()
    {
        var marker = UniqueSleepSeconds();
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(500));
        var stopwatch = Stopwatch.StartNew();

        var act = () => _runner.RunAsync(Shell($"sleep {marker} & wait", timeout: TimeSpan.FromSeconds(60)), cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        stopwatch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(10));
        await AssertNoProcessWithArgumentAsync(marker);
    }

    // A sleep length like "30.4821" makes the child easy to find with pgrep.
    private static string UniqueSleepSeconds() => $"30.{Random.Shared.Next(1000, 9999)}";

    private static async Task AssertNoProcessWithArgumentAsync(string marker)
    {
        // Give the OS a moment to reap the killed processes.
        for (var attempt = 0; attempt < 20; attempt++)
        {
            if (!await IsRunningAsync(marker))
                return;
            await Task.Delay(100);
        }

        (await IsRunningAsync(marker)).Should().BeFalse($"no process with '{marker}' should be left running");
    }

    private static async Task<bool> IsRunningAsync(string marker)
    {
        using var pgrep = Process.Start(new ProcessStartInfo("pgrep", ["-f", $"sleep {marker}"])
        {
            RedirectStandardOutput = true,
            UseShellExecute = false,
        })!;
        await pgrep.StandardOutput.ReadToEndAsync();
        await pgrep.WaitForExitAsync();
        return pgrep.ExitCode == 0;
    }
}
