using Deckster.Core.Games.Common;

namespace Deckster.Games.Hearts;

public class HeartsPlayer
{
    public Guid Id { get; init; }
    public string Name { get; init; } = "";
    public List<Card> Cards { get; init; } = [];
    public List<Card> CardsToPass { get; init; } = [];
    public bool HasPassed { get; set; }
    public int RoundScore { get; set; }
    public int TotalScore { get; set; }
    public Card? PlayedCard { get; set; }

    public static readonly HeartsPlayer Null = new()
    {
        Id = Guid.Empty,
        Name = "Null Player"
    };

    public bool HasCard(Card card) => Cards.Contains(card);

    public bool HasTwoOfClubs() => Cards.Any(c => c.Suit == Suit.Clubs && c.Rank == 2);

    public bool HasOnlySuit(Suit suit) => Cards.All(c => c.Suit == suit);

    public bool HasSuit(Suit suit) => Cards.Any(c => c.Suit == suit);

    public void ClearPlayedCard() => PlayedCard = null;
}
