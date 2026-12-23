using Microsoft.Extensions.Options;

namespace Application.IdeaGeneration;

/// <summary>
/// Checks <see cref="IdeaGeneratorOptions"/> when the app starts, so a bad config fails fast.
/// </summary>
public sealed class IdeaGeneratorOptionsValidator : IValidateOptions<IdeaGeneratorOptions>
{
    public ValidateOptionsResult Validate(string? name, IdeaGeneratorOptions options)
    {
        var errors = new List<string>();
        var section = IdeaGeneratorOptions.SectionName;

        if (!IdeaProviders.All.Contains(options.Provider, StringComparer.Ordinal))
        {
            errors.Add(
                $"{section}:Provider has unknown value '{options.Provider}'. " +
                $"Use one of: {string.Join(", ", IdeaProviders.All)}.");
        }

        if (options.TimeoutSeconds <= 0)
            errors.Add($"{section}:TimeoutSeconds must be greater than 0, but it is {options.TimeoutSeconds}.");

        if (options.Provider == IdeaProviders.ClaudeCli && string.IsNullOrWhiteSpace(options.ClaudeCli.Executable))
            errors.Add($"{section}:ClaudeCli:Executable must not be empty when Provider is ClaudeCli.");

        if (options.Provider == IdeaProviders.CodexCli && string.IsNullOrWhiteSpace(options.CodexCli.Executable))
            errors.Add($"{section}:CodexCli:Executable must not be empty when Provider is CodexCli.");

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}
