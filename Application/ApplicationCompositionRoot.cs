using Application.Dictionary;
using Application.IdeaGeneration;
using Microsoft.Extensions.DependencyInjection;

namespace Application;

public static class ApplicationCompositionRoot
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton<IDictionaryService, StubDictionaryService>();
        services.AddScoped<IStartupIdeaGenerator, StubIdeaGenerator>();
        return services;
    }
}
