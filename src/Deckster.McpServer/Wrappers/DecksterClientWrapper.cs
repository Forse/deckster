using Deckster.Client;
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
}
