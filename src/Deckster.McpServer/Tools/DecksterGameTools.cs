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

    [McpServerTool]
    [Description("Lists all currently active games for a specific game type. Returns game data as JSON.")]
    public async Task<string> GetActiveGamesAsync(string gameType)
    {
        if (_clientWrapper == null)
        {
            throw new InvalidOperationException("Client wrapper is not configured");
        }

        return await _clientWrapper.GetActiveGamesAsync(gameType);
    }

    [McpServerTool]
    [Description("Gets the current state of a specific game. Returns detailed game state as JSON.")]
    public async Task<string> GetGameStateAsync(string gameType, string gameName)
    {
        if (_clientWrapper == null)
        {
            throw new InvalidOperationException("Client wrapper is not configured");
        }

        return await _clientWrapper.GetGameStateAsync(gameType, gameName);
    }

    [McpServerTool]
    [Description("Deletes a game from the server. Use with caution as this permanently removes the game.")]
    public async Task DeleteGameAsync(string gameType, string gameName)
    {
        if (_clientWrapper == null)
        {
            throw new InvalidOperationException("Client wrapper is not configured");
        }

        await _clientWrapper.DeleteGameAsync(gameType, gameName);
    }

    [McpServerTool]
    [Description("Gets an overview of a specific game type, including available games and statistics. Returns data as JSON.")]
    public async Task<string> GetGameOverviewAsync(string gameType)
    {
        if (_clientWrapper == null)
        {
            throw new InvalidOperationException("Client wrapper is not configured");
        }

        return await _clientWrapper.GetGameOverviewAsync(gameType);
    }

    [McpServerTool]
    [Description("Gets a specific historical/completed game by its ID. Returns full game history as JSON.")]
    public async Task<string> GetHistoricalGameAsync(string gameType, string gameId)
    {
        if (_clientWrapper == null)
        {
            throw new InvalidOperationException("Client wrapper is not configured");
        }

        return await _clientWrapper.GetHistoricalGameAsync(gameType, gameId);
    }

    [McpServerTool]
    [Description("Gets a specific version/snapshot of a historical game. Returns game state at that version as JSON.")]
    public async Task<string> GetHistoricalGameVersionAsync(string gameType, string gameId, int version)
    {
        if (_clientWrapper == null)
        {
            throw new InvalidOperationException("Client wrapper is not configured");
        }

        return await _clientWrapper.GetHistoricalGameVersionAsync(gameType, gameId, version);
    }

    [McpServerTool]
    [Description("Gets metadata information about a specific game type (rules, requirements, etc.). Returns metadata as JSON.")]
    public async Task<string> GetGameMetadataAsync(string gameType)
    {
        if (_clientWrapper == null)
        {
            throw new InvalidOperationException("Client wrapper is not configured");
        }

        return await _clientWrapper.GetGameMetadataAsync(gameType);
    }

    [McpServerTool]
    [Description("Gets a human-readable description of a specific game type including rules and how to play.")]
    public async Task<string> GetGameDescriptionAsync(string gameType)
    {
        if (_clientWrapper == null)
        {
            throw new InvalidOperationException("Client wrapper is not configured");
        }

        return await _clientWrapper.GetGameDescriptionAsync(gameType);
    }

    [McpServerTool]
    [Description("Gets information about the currently authenticated user. Returns user data as JSON.")]
    public async Task<string> GetCurrentUserAsync()
    {
        if (_clientWrapper == null)
        {
            throw new InvalidOperationException("Client wrapper is not configured");
        }

        return await _clientWrapper.GetCurrentUserAsync();
    }

    [McpServerTool]
    [Description("Gets metadata about message types used in the Deckster system. Returns message metadata as JSON.")]
    public async Task<string> GetMessageMetadataAsync()
    {
        if (_clientWrapper == null)
        {
            throw new InvalidOperationException("Client wrapper is not configured");
        }

        return await _clientWrapper.GetMessageMetadataAsync();
    }
}
