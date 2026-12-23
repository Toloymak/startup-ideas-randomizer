namespace Application.IdeaGeneration.Cli;

/// <summary>
/// A CLI provider could not produce an idea (bad exit code, empty output, failed start, timeout).
/// </summary>
public sealed class CliIdeaGenerationException : Exception
{
    public CliIdeaGenerationException(string message) : base(message)
    {
    }

    public CliIdeaGenerationException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
