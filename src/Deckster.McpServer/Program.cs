using Deckster.McpServer.Configuration;
using Deckster.McpServer.Tools;
using Deckster.McpServer.Wrappers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol;

namespace Deckster.McpServer;

public class Program
{
    public static async Task Main(string[] args)
    {
        var configuration = DecksterConfiguration.FromEnvironment();

        var builder = Host.CreateApplicationBuilder(args);

        // Configure logging
        builder.Logging.ClearProviders();
        builder.Logging.AddConsole();
        builder.Logging.SetMinimumLevel(LogLevel.Information);

        // Register services
        builder.Services.AddSingleton(configuration);

        // Create and register DecksterClientWrapper asynchronously
        var clientWrapper = await DecksterClientWrapper.CreateAsync(configuration);
        builder.Services.AddSingleton(clientWrapper);

        // Register DecksterGameTools
        builder.Services.AddSingleton<DecksterGameTools>();

        // Configure MCP server
        builder.Services.AddMcpServer()
            .WithStdioServerTransport()
            .WithTool<DecksterGameTools>();

        var host = builder.Build();
        await host.RunAsync();
    }
}
