using Deckster.Core.Protocol;

namespace Deckster.Core.Games.CardsAgainstHumanity;

public class PlayerViewOfGame : DecksterResponse
{
    public List<WhiteCard> WhiteCards { get; init; } = [];
}