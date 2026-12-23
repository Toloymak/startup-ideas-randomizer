using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace Application.IdeaGeneration.Cli;

/// <summary>
/// Real <see cref="ICliProcessRunner"/> based on <see cref="Process"/>.
/// </summary>
public sealed class ProcessCliRunner : ICliProcessRunner
{
    // How long to wait for the output pipes to close after the process tree is killed.
    private static readonly TimeSpan OutputDrainTimeout = TimeSpan.FromSeconds(5);

    public async Task<CliProcessResult> RunAsync(CliProcessRequest request, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var startInfo = new ProcessStartInfo(request.FileName)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            WorkingDirectory = request.WorkingDirectory,
        };

        foreach (var argument in request.Arguments)
            startInfo.ArgumentList.Add(argument);

        foreach (var variable in request.EnvironmentVariablesToRemove)
            startInfo.Environment.Remove(variable);

        using var process = new Process { StartInfo = startInfo };

        try
        {
            process.Start();
        }
        catch (Win32Exception ex)
        {
            throw new CliIdeaGenerationException(
                $"Could not start '{request.FileName}': {ex.Message}. " +
                "Check that the CLI is installed and on PATH, or set the full path in config.",
                ex);
        }

        var stdoutTask = process.StandardOutput.ReadToEndAsync(CancellationToken.None);
        var stderrTask = process.StandardError.ReadToEndAsync(CancellationToken.None);

        using var timeoutCts = new CancellationTokenSource(request.Timeout);
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct, timeoutCts.Token);

        try
        {
            await WriteStandardInputAsync(process, request.StandardInput, linkedCts.Token);
            await process.WaitForExitAsync(linkedCts.Token);
        }
        catch (OperationCanceledException) when (linkedCts.IsCancellationRequested)
        {
            KillProcessTree(process);
            var stderrAfterKill = await ReadAfterKillAsync(stderrTask);

            if (ct.IsCancellationRequested)
                throw new OperationCanceledException($"'{request.FileName}' was cancelled and killed.", ct);

            throw new TimeoutException(
                $"'{request.FileName}' did not finish in {request.Timeout.TotalSeconds:0} s and was killed. " +
                $"Stderr: {OutputTail.Of(stderrAfterKill)}");
        }

        var stdout = await stdoutTask;
        var stderr = await stderrTask;
        return new CliProcessResult(process.ExitCode, stdout, stderr);
    }

    private static async Task WriteStandardInputAsync(Process process, string? input, CancellationToken ct)
    {
        try
        {
            if (!string.IsNullOrEmpty(input))
                await process.StandardInput.WriteAsync(input.AsMemory(), ct);
            process.StandardInput.Close();
        }
        catch (IOException) when (process.HasExited)
        {
            // The process exited before it read all of stdin (broken pipe).
            // This is not the real error: the caller sees the exit code and stderr instead.
        }
    }

    private static void KillProcessTree(Process process)
    {
        try
        {
            process.Kill(entireProcessTree: true);
        }
        catch (InvalidOperationException) when (process.HasExited)
        {
            // The process exited on its own between the cancel and the kill. Nothing to kill.
        }
    }

    private static async Task<string> ReadAfterKillAsync(Task<string> outputTask)
    {
        try
        {
            return await outputTask.WaitAsync(OutputDrainTimeout);
        }
        catch (TimeoutException)
        {
            return "(not available: output pipe did not close after kill)";
        }
    }
}
