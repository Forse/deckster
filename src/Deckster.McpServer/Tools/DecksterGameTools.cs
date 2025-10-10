namespace Deckster.McpServer.Tools;

public class DecksterGameTools
{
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

    public Task<string> ListAvailableGames() =>
        Task.FromResult(string.Join("\n", AvailableGames));
}
