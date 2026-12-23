using Shared.Models;

namespace Application.IdeaGeneration;

/// <summary>
/// Placeholder implementation. Replace with a real AI provider when ready.
/// </summary>
public sealed class StubIdeaGenerator : IStartupIdeaGenerator
{
    public const string ConditionPrefix = "Extra condition: ";

    private static readonly string[] Templates =
    [
        "A {0}-powered platform that uses {1} to help {2} professionals {3} more effectively.",
        "An AI-driven {0} service that turns {1} into {2} for {3} enthusiasts.",
        "A subscription app where {0} meets {1}: helping users {2} their {3} goals.",
        "A marketplace connecting {0} experts with people who want to {1} through {2} and {3}.",
        "A {0} analytics tool that predicts {1} trends and automates {2} for {3} teams."
    ];

    public Task<string> GenerateAsync(IReadOnlyList<string> words, string? condition = null, CancellationToken ct = default)
    {
        var template = Templates[Random.Shared.Next(Templates.Length)];
        var padded = Enumerable.Range(0, 4).Select(i => words[i % words.Count]).ToArray();
        var idea = string.Format(template, padded[0], padded[1], padded[2], padded[3]);

        // Show the condition as a second line, so it is visible in Stub mode.
        var cleanCondition = IdeaCondition.Normalize(condition);
        if (cleanCondition is not null)
            idea += "\n" + ConditionPrefix + cleanCondition;

        return Task.FromResult(idea);
    }
}
