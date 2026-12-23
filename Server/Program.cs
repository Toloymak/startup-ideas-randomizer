using Application;
using Client;
using ModelContextProtocol.AspNetCore;
using MudBlazor.Services;
using Server.Components;
using Server.Endpoints;
using Server.Hosting;
using Server.Mcp;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddInteractiveWebAssemblyComponents();

builder.Services.AddMudServices();
builder.Services.AddApplication(builder.Configuration);
builder.Services.AddClientServices(SelfBaseAddress.Resolve);

// MCP server for local agents (Claude Code, Codex). Stateless Streamable HTTP at /mcp.
builder.Services.AddMcpServer()
    .WithHttpTransport(options => options.SessionMode = HttpServerSessionMode.Stateless)
    .WithTools<StartupRandomizerTools>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStaticFiles();
app.UseAntiforgery();

app.RegisterAllEndpoints();
app.MapMcp("/mcp");

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(Client._Imports).Assembly);

app.Run();
