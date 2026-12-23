namespace Application.IdeaGeneration.Cli;

/// <summary>
/// Runs a command-line program and returns its output.
/// Exists so CLI generators can be tested without starting real processes.
/// </summary>
public interface ICliProcessRunner
{
    /// <summary>
    /// Runs the program and waits for it to exit.
    /// Throws <see cref="TimeoutException"/> when <see cref="CliProcessRequest.Timeout"/> passes,
    /// and <see cref="OperationCanceledException"/> when <paramref name="ct"/> is cancelled.
    /// In both cases the whole process tree is killed first.
    /// </summary>
    Task<CliProcessResult> RunAsync(CliProcessRequest request, CancellationToken ct = default);
}

/// <param name="FileName">Program name (looked up on PATH) or full path.</param>
/// <param name="Arguments">Arguments, passed one by one (never joined into one string).</param>
/// <param name="StandardInput">Text written to stdin, then stdin is closed. Null means empty stdin.</param>
/// <param name="WorkingDirectory">Directory the process starts in.</param>
/// <param name="EnvironmentVariablesToRemove">Variables removed from the inherited environment.</param>
/// <param name="Timeout">Max run time before the process tree is killed.</param>
public sealed record CliProcessRequest(
    string FileName,
    IReadOnlyList<string> Arguments,
    string? StandardInput,
    string WorkingDirectory,
    IReadOnlyCollection<string> EnvironmentVariablesToRemove,
    TimeSpan Timeout);

public sealed record CliProcessResult(int ExitCode, string StandardOutput, string StandardError);
