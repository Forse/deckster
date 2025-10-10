using Deckster.Client;
using Deckster.Client.Games.CrazyEights;
using Deckster.McpServer.Configuration;

namespace Deckster.McpServer.Wrappers;

public class DecksterClientWrapper
{
    private readonly DecksterClient _client;

    public DecksterClientWrapper(DecksterClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    public static async Task<DecksterClientWrapper> CreateAsync(DecksterConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var client = await DecksterClient.LogInOrRegisterAsync(
            configuration.ServerUrl,
            configuration.Username,
            configuration.Password);

        return new DecksterClientWrapper(client);
    }

    public async Task<string> CreateGameAsync(string gameType, string gameName)
    {
        ArgumentNullException.ThrowIfNull(gameType);
        ArgumentNullException.ThrowIfNull(gameName);

        var gameInfo = gameType switch
        {
            "CrazyEights" => await _client.CrazyEights().CreateAsync(gameName),
            _ => throw new ArgumentException($"Unknown game type: {gameType}", nameof(gameType))
        };

        return gameInfo.Id;
    }

    public async Task AddBotAsync(string gameType, string gameId)
    {
        ArgumentNullException.ThrowIfNull(gameType);
        ArgumentNullException.ThrowIfNull(gameId);

        switch (gameType)
        {
            case "CrazyEights":
                await _client.CrazyEights().AddBotAsync(gameId);
                break;
            default:
                throw new ArgumentException($"Unknown game type: {gameType}", nameof(gameType));
        }
    }

    public async Task StartGameAsync(string gameType, string gameId)
    {
        ArgumentNullException.ThrowIfNull(gameType);
        ArgumentNullException.ThrowIfNull(gameId);

        switch (gameType)
        {
            case "CrazyEights":
                await _client.CrazyEights().StartGameAsync(gameId);
                break;
            default:
                throw new ArgumentException($"Unknown game type: {gameType}", nameof(gameType));
        }
    }
}
