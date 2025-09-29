using Deckster.Core.Games.Common;
using Deckster.Games;

namespace Deckster.Server.Controllers;

public class GameVm
{
    public required string GameType { get; init; }
    public required string Name { get; init; }
    public GameState State { get; init; }
    public ICollection<PlayerData> Players { get; init; } = [];
}

public class GameOverviewVm
{
    public required string GameType { get; init; }
    public List<GameVm> Games { get; init; } = [];
}
