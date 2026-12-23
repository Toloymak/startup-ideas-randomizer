using Microsoft.Extensions.Options;

namespace Application.IdeaGeneration.Cli;

/// <summary>
/// Shared logic for generators that call a local AI CLI: builds the prompt, runs the CLI
/// in an empty temp directory, checks the result and trims the output.
/// </summary>
public abstract class CliIdeaGenerator : IStartupIdeaGenerator
{
    private readonly ICliProcessRunner _runner;
    private readonly IdeaGeneratorOptions _options;

    protected CliIdeaGenerator(ICliProcessRunner runner, IOptions<IdeaGeneratorOptions> options)
    {
        _runner = runner;
        _options = options.Value;
    }

    /// <summary>Name used in error messages, e.g. "claude CLI".</summary>
    protected abstract string DisplayName { get; }

    protected abstract CliProviderOptions ProviderOptions(IdeaGeneratorOptions options);

    /// <summary>Builds the CLI arguments. The prompt is sent on stdin, not as an argument.</summary>
    protected abstract IReadOnlyList<string> BuildArguments(CliProviderOptions provider, string workingDirectory);

    public async Task<string> GenerateAsync(IReadOnlyList<string> words, string? condition = null, CancellationToken ct = default)
    {
        var provider = ProviderOptions(_options);
        var timeout = TimeSpan.FromSeconds(_options.TimeoutSeconds);

        // A neutral, empty directory: the CLI must not see the repo or any project config.
        var workingDirectory = Directory.CreateTempSubdirectory("startup-idea-");
        try
        {
            var request = new CliProcessRequest(
                FileName: provider.Executable,
                Arguments: BuildArguments(provider, workingDirectory.FullName),
                StandardInput: IdeaPrompt.Build(words, condition),
                WorkingDirectory: workingDirectory.FullName,
                EnvironmentVariablesToRemove: CliEnvironment.VariablesToRemove,
                Timeout: timeout);

            CliProcessResult result;
            try
            {
                result = await _runner.RunAsync(request, ct);
            }
            catch (TimeoutException ex)
            {
                throw new CliIdeaGenerationException(
                    $"{DisplayName} timed out after {_options.TimeoutSeconds} s. {ex.Message}", ex);
            }

            if (result.ExitCode != 0)
            {
                throw new CliIdeaGenerationException(
                    $"{DisplayName} failed with exit code {result.ExitCode}. " +
                    $"Stderr: {OutputTail.Of(result.StandardError)}");
            }

            var idea = result.StandardOutput.Trim();
            if (idea.Length == 0)
            {
                throw new CliIdeaGenerationException(
                    $"{DisplayName} returned empty output. Stderr: {OutputTail.Of(result.StandardError)}");
            }

            return idea;
        }
        finally
        {
            workingDirectory.Delete(recursive: true);
        }
    }
}
