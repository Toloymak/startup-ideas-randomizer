using Application.Dictionary;
using Application.IdeaGeneration;
using Application.IdeaGeneration.Cli;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Application;

public static class ApplicationCompositionRoot
{
    public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IDictionaryService, StubDictionaryService>();
        services.AddIdeaGeneration(configuration);
        return services;
    }

    private static void AddIdeaGeneration(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<IdeaGeneratorOptions>()
            .Bind(configuration.GetSection(IdeaGeneratorOptions.SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<IdeaGeneratorOptions>, IdeaGeneratorOptionsValidator>();

        services.AddSingleton<ICliProcessRunner, ProcessCliRunner>();
        services.AddScoped<StubIdeaGenerator>();
        services.AddScoped<ClaudeCliIdeaGenerator>();
        services.AddScoped<CodexCliIdeaGenerator>();

        services.AddScoped<IStartupIdeaGenerator>(sp =>
            sp.GetRequiredService<IOptions<IdeaGeneratorOptions>>().Value.Provider switch
            {
                IdeaProviders.ClaudeCli => sp.GetRequiredService<ClaudeCliIdeaGenerator>(),
                IdeaProviders.CodexCli => sp.GetRequiredService<CodexCliIdeaGenerator>(),
                IdeaProviders.Stub => sp.GetRequiredService<StubIdeaGenerator>(),
                var other => throw new InvalidOperationException($"Unknown idea provider '{other}'."),
            });
    }
}
