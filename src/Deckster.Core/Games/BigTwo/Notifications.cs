using Deckster.Core.Games.Common;
using Deckster.Core.Protocol;

namespace Deckster.Core.Games.BigTwo;

public class PlayerPassedNotification : DecksterNotification
{
    public Guid PlayerId { get; set; }
}

public class PlayerPutCardsNotification : DecksterNotification
{
    public Guid PlayerId { get; set; }
    public List<Card> Cards { get; set; } = [];
}

public class AllOtherPlayersPassedNotification : DecksterNotification;

public class GameStartedNotification : DecksterNotification
{
    public Guid GameId { get; init; }
}

public class GameEndedNotification : DecksterNotification
{
    public required List<PlayerData> Players { get; init; }
    public Guid WinnerId { get; set; }
    public required string WinnerName { get; set; }
}

public class PlayerIsDoneNotification : DecksterNotification
{
    public Guid PlayerId { get; init; }
}

public class ItsYourTurnNotification : DecksterNotification
{
    public required PlayerViewOfGame PlayerViewOfGame { get; init; }
}