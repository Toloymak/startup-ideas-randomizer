using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;

namespace Server.Hosting;

/// <summary>
/// Finds the base address the server can use to call its own API.
/// Pages that run on the server (prerender and interactive server mode) call the API with the Refit client,
/// so that client needs the address of this server.
/// </summary>
public static class SelfBaseAddress
{
    /// <summary>Optional setting that wins over the listening address, e.g. "http://localhost:5035/".</summary>
    public const string ConfigKey = "SelfBaseAddress";

    public static Uri Resolve(IServiceProvider sp)
    {
        var configured = sp.GetRequiredService<IConfiguration>()[ConfigKey];
        if (!string.IsNullOrWhiteSpace(configured))
            return new Uri(configured);

        var addresses = sp.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()?.Addresses ?? [];
        var address = addresses.FirstOrDefault(a => a.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
                      ?? addresses.FirstOrDefault()
                      ?? throw new InvalidOperationException(
                          $"The server has no listening address yet. Set '{ConfigKey}' in configuration.");

        return ToLoopback(address);
    }

    /// <summary>
    /// Turns a listening address into one we can call: wildcard hosts such as "*", "+", "0.0.0.0" and "[::]"
    /// become "localhost". The result always ends with "/".
    /// </summary>
    public static Uri ToLoopback(string listeningAddress)
    {
        var binding = BindingAddress.Parse(listeningAddress);
        var host = binding.Host is "*" or "+" or "0.0.0.0" or "[::]" ? "localhost" : binding.Host;
        return new UriBuilder(binding.Scheme, host, binding.Port, binding.PathBase + "/").Uri;
    }
}
