using Client.Services;
using Microsoft.Extensions.DependencyInjection;
using Refit;

namespace Client;

/// <summary>
/// Services the Client pages need. Blazor Auto prerenders and may run pages on the server,
/// so both Client/Program.cs and Server/Program.cs call this method.
/// </summary>
public static class ClientCompositionRoot
{
    /// <summary>
    /// Idea generation can take up to a minute with a real AI provider,
    /// so the HTTP timeout is well above that.
    /// </summary>
    public static readonly TimeSpan ApiTimeout = TimeSpan.FromSeconds(150);

    /// <param name="services">The service collection.</param>
    /// <param name="getApiBaseAddress">Returns the base address of the Server API.</param>
    public static IServiceCollection AddClientServices(
        this IServiceCollection services,
        Func<IServiceProvider, Uri> getApiBaseAddress)
    {
        services.AddScoped<LocalHistoryService>();
        services.AddScoped<LocalConditionService>();

        services.AddRefitClient<IApiClient>()
            .ConfigureHttpClient((sp, client) =>
            {
                client.BaseAddress = getApiBaseAddress(sp);
                client.Timeout = ApiTimeout;
            });

        return services;
    }
}
