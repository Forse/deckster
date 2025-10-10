using Deckster.Core.Protocol;

namespace Deckster.Core.Games.CardsAgainstHumanity;

public class GameStartedNotification : DecksterNotification
{
    public Guid GameId { get; init; }
    public required PlayerViewOfGame PlayerViewOfGame { get; init; }
}

public class YouAreCzarNotification : DecksterNotification
{
    public required BlackCard BlackCard { get; init; }
}

public class PlayerIsCzarNotification : DecksterNotification
{
    public Guid PlayerId { get; init; }
    public required BlackCard BlackCard { get; init; }
}

public class PlayerPutWhiteCardsNotification : DecksterNotification
{
    public required Guid PlayerId { get; init; }
}

public class PickTheFunniestCardsNotification : DecksterNotification
{
    public required List<List<WhiteCard>> WhiteCards { get; init; }
}

public class RoundEndedNotification : DecksterNotification
{
    public Guid WinnerId { get; init; }
    public required string Phrase { get; init; }
}

public class GameEndedNotification : DecksterNotification
{
    public Guid WinnerId { get; init; }
}

public class PickFunniestCardsRequest : DecksterRequest
{
    public required List<WhiteCard> FunniestCards { get; init; } = [];
}

public class PlayWhiteCardsRequest : DecksterRequest
{
    public WhiteCard[] WhiteCards { get; init; } = [];
}