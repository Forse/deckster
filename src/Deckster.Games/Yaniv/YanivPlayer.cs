using Deckster.Core.Collections;
using Deckster.Core.Games.Common;
using Deckster.Core.Games.Yaniv;

namespace Deckster.Games.Yaniv;

public class YanivPlayer
{
    public Guid Id { get; init; }
    public required string Name { get; init; }
    public List<Card> CardsOnHand { get; init; } = [];
    public int SumOnHand => CardsOnHand.SumYanivPoints();
    public int Points { get; set; }
    public int Penalty { get; set; }
    public int TotalPoints => Points + Penalty;

    public static YanivPlayer Null => new()
    {
        Id = Guid.Empty,
        Name = "Ing. Kognito"
    };

    public bool HasCards(Card[] cards)
    {
        return CardsOnHand.ContainsAll(cards);
    }

    public override string ToString()
    {
        return $"{Name} ({Id})"; 
    }
}