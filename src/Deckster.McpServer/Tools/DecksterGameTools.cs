using System.ComponentModel;
using Deckster.McpServer.Wrappers;
using ModelContextProtocol.Server;

namespace Deckster.McpServer.Tools;

[McpServerToolType]
public class DecksterGameTools
{
    private readonly DecksterClientWrapper? _clientWrapper;

    private static readonly string[] AvailableGames =
    [
        "CrazyEights",
        "Bullshit",
        "Idiot",
        "Uno",
        "Yaniv",
        "Gabong",
        "TexasHoldEm"
    ];

    public DecksterGameTools(DecksterClientWrapper? clientWrapper = null)
    {
        _clientWrapper = clientWrapper;
    }

    [McpServerTool]
    [Description("Lists all available card games that can be played on Deckster server")]
    public Task<string> ListAvailableGames() =>
        Task.FromResult(string.Join("\n", AvailableGames));

    [McpServerTool]
    [Description("Creates a new game on the Deckster server. Returns the game ID.")]
    public async Task<string> CreateGameAsync(string gameType, string gameName)
    {
        if (_clientWrapper == null)
        {
            throw new InvalidOperationException("Client wrapper is not configured");
        }

        return await _clientWrapper.CreateGameAsync(gameType, gameName);
    }

    [McpServerTool]
    [Description("Adds an AI bot player to an existing game")]
    public async Task AddBotAsync(string gameType, string gameId)
    {
        if (_clientWrapper == null)
        {
            throw new InvalidOperationException("Client wrapper is not configured");
        }

        await _clientWrapper.AddBotAsync(gameType, gameId);
    }

    [McpServerTool]
    [Description("Starts an existing game that has enough players")]
    public async Task StartGameAsync(string gameType, string gameId)
    {
        if (_clientWrapper == null)
        {
            throw new InvalidOperationException("Client wrapper is not configured");
        }

        await _clientWrapper.StartGameAsync(gameType, gameId);
    }

    [McpServerTool]
    [Description("Lists previous/historical games for a specific game type. Returns game data as JSON.")]
    public async Task<string> GetPreviousGamesAsync(string gameType)
    {
        if (_clientWrapper == null)
        {
            throw new InvalidOperationException("Client wrapper is not configured");
        }

        return await _clientWrapper.GetPreviousGamesAsync(gameType);
    }
}
