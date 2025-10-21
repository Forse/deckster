using Deckster.Core.Games.Common;
using Deckster.Core.Protocol;

namespace Deckster.Core.Games.Hearts;

public class GameStartedNotification : DecksterNotification
{
    public Guid GameId { get; init; }
    public required PlayerViewOfGame PlayerViewOfGame { get; init; } 
}

public class TimeToExchangeCardsNotification : DecksterNotification
{
    public Direction Direction { get; init; }
    public required PlayerViewOfGame PlayerViewOfGame { get; init; }
}

public class ReceivedCardsNotification : DecksterNotification
{
    public Guid SenderId { get; init; }
    public Card[] NewCards { get; init; } = [];
    public required PlayerViewOfGame PlayerViewOfGame { get; init; }
}

public class WaitingForOpponentNotification : DecksterNotification
{
    public Guid? PlayerId { get; init; }
}

public class ItsYourTurnNotification : DecksterNotification
{
    public required PlayerViewOfGame PlayerViewOfGame { get; init; }
}

public class PlayerWonTrickNotification : DecksterNotification
{
    public required OtherHeartsPlayer Player { get; init; }
    public int PointsAdded { get; set; }
}

public class PlayerPutCardNotification : DecksterNotification
{
    public Guid PlayerId { get; init; }
    public Card Card { get; init; }
}

public class GameOverNotification : DecksterNotification
{
    public List<OtherHeartsPlayer> Results { get; set; } = [];
}