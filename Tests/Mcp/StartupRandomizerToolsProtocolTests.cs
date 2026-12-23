using System.IO.Pipelines;
using System.Text.Json;
using Application.Dictionary;
using Application.IdeaGeneration;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Server.Mcp;

namespace Tests.Mcp;

/// <summary>
/// Runs the tools through the real MCP SDK (in-memory pipes, no HTTP)
/// to check tool names and how errors reach the client.
/// </summary>
public class StartupRandomizerToolsProtocolTests
{
    [Fact]
    public async Task Lists_both_tools_with_snake_case_names()
    {
        await using var session = await McpSession.StartAsync(new FakeIdeaGenerator("idea"));

        var tools = await session.Client.ListToolsAsync();

        tools.Select(t => t.Name).Should().BeEquivalentTo("get_random_words", "generate_startup_idea");
        tools.Should().OnlyContain(t => !string.IsNullOrWhiteSpace(t.Description));
    }

    [Fact]
    public async Task Get_random_words_returns_words_as_json()
    {
        await using var session = await McpSession.StartAsync(new FakeIdeaGenerator("idea"));

        var result = await session.Client.CallToolAsync(
            "get_random_words", new Dictionary<string, object?> { ["count"] = 2, ["types"] = new[] { "noun" } });

        result.IsError.Should().NotBe(true);
        var text = result.Content.OfType<TextContentBlock>().Single().Text;
        JsonDocument.Parse(text).RootElement.GetProperty("words").GetArrayLength().Should().Be(2);
    }

    [Fact]
    public async Task Generator_exception_comes_back_as_tool_error_with_readable_message()
    {
        var generator = new FakeIdeaGenerator((_, _) => throw new InvalidOperationException("provider is down"));
        await using var session = await McpSession.StartAsync(generator);

        var result = await session.Client.CallToolAsync("generate_startup_idea");

        result.IsError.Should().BeTrue();
        result.Content.OfType<TextContentBlock>().Single().Text
            .Should().Contain("Could not generate a startup idea: provider is down");

        // The session still works after the error.
        var tools = await session.Client.ListToolsAsync();
        tools.Should().HaveCount(2);
    }

    [Fact]
    public async Task Generate_startup_idea_takes_condition_and_returns_it_as_json()
    {
        var generator = new FakeIdeaGenerator("idea");
        await using var session = await McpSession.StartAsync(generator);

        var result = await session.Client.CallToolAsync(
            "generate_startup_idea",
            new Dictionary<string, object?> { ["words"] = new[] { "coffee" }, ["condition"] = "Only software products" });

        result.IsError.Should().NotBe(true);
        generator.Conditions.Should().ContainSingle().Which.Should().Be("Only software products");
        var text = result.Content.OfType<TextContentBlock>().Single().Text;
        JsonDocument.Parse(text).RootElement.GetProperty("condition").GetString().Should().Be("Only software products");
    }

    private sealed class McpSession : IAsyncDisposable
    {
        private readonly ServiceProvider _services;
        private readonly McpServer _server;
        private readonly Task _serverRun;

        private McpSession(ServiceProvider services, McpServer server, Task serverRun, McpClient client)
        {
            _services = services;
            _server = server;
            _serverRun = serverRun;
            Client = client;
        }

        public McpClient Client { get; }

        public static async Task<McpSession> StartAsync(IStartupIdeaGenerator generator)
        {
            var services = new ServiceCollection();
            services.AddSingleton<IDictionaryService>(new FakeDictionaryService("rocket", "cloud", "scale", "smart", "hub"));
            services.AddSingleton(generator);
            services.AddMcpServer().WithTools<StartupRandomizerTools>();
            var provider = services.BuildServiceProvider();

            Pipe clientToServer = new(), serverToClient = new();
            var server = McpServer.Create(
                new StreamServerTransport(clientToServer.Reader.AsStream(), serverToClient.Writer.AsStream()),
                new McpServerOptions { ToolCollection = [.. provider.GetServices<McpServerTool>()] },
                serviceProvider: provider);
            var serverRun = server.RunAsync();

            var client = await McpClient.CreateAsync(
                new StreamClientTransport(clientToServer.Writer.AsStream(), serverToClient.Reader.AsStream()));

            return new McpSession(provider, server, serverRun, client);
        }

        public async ValueTask DisposeAsync()
        {
            await Client.DisposeAsync();
            await _server.DisposeAsync();
            await _serverRun;
            await _services.DisposeAsync();
        }
    }
}
