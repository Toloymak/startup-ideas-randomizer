using System.Reflection;

namespace Server.Endpoints;

public static class EndpointExtensions
{
    public static void RegisterAllEndpoints(this IEndpointRouteBuilder app)
    {
        var endpointTypes = Assembly.GetExecutingAssembly()
            .GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false }
                        && t.GetInterfaces().Any(i => i == typeof(IEndpointDefinition)));

        foreach (var type in endpointTypes)
        {
            var method = type.GetMethod(nameof(IEndpointDefinition.Define),
                BindingFlags.Static | BindingFlags.Public);
            method?.Invoke(null, [app]);
        }
    }
}
