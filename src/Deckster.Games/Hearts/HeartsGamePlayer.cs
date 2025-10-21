using Deckster.Core.Games.Common;

namespace Deckster.Games.Hearts;

public class HeartsGamePlayer
{
    public Guid Id { get; init; }
    public string Name { get; init; } = "";
    public List<Card> Hand { get; init; } = [];
    public List<Card> CardsWon { get; init; } = [];
    public int Points { get; set; }


    public bool HasSuitOnHand(Suit suit) => Hand.Any(x => x.Suit == suit);
}