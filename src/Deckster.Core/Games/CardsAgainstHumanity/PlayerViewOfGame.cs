using Deckster.Core.Protocol;

namespace Deckster.Core.Games.CardsAgainstHumanity;

public class PlayerViewOfGame : DecksterResponse
{
    public WhiteCard[] WhiteCards { get; init; } = [];
}