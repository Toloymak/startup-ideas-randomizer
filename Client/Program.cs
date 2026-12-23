using Client;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.Services.AddMudServices();

var apiBaseAddress = new Uri(builder.HostEnvironment.BaseAddress);
builder.Services.AddClientServices(_ => apiBaseAddress);

await builder.Build().RunAsync();
