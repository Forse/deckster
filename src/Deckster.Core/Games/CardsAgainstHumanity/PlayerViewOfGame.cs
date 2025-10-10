using Deckster.Core.Protocol;

namespace Deckster.Core.Games.CardsAgainstHumanity;

public class PlayerViewOfGame : DecksterResponse
{
    public WhiteCard[] WhiteCards { get; init; } = [];
    public OtherCardsAgainstHumanityPlayer[] OtherPlayers { get; init; } = [];
}

public class OtherCardsAgainstHumanityPlayer
{
    public Guid PlayerId { get; init; }
    public required string Name { get; init; }
}