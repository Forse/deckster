using System.ComponentModel;
using ModelContextProtocol.Server;

namespace Deckster.McpServer.Tools;

[McpToolType]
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

    [McpTool]
    [Description("Lists all available card games that can be played on Deckster server")]
    public Task<string> ListAvailableGames() =>
        Task.FromResult(string.Join("\n", AvailableGames));
}
