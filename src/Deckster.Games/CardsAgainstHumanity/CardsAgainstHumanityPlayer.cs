using Deckster.Core.Collections;
using Deckster.Core.Games.CardsAgainstHumanity;

namespace Deckster.Games.CardsAgainstHumanity;

public class CardsAgainstHumanityPlayer
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public List<WhiteCard> WhiteCards { get; init; } = [];
    public List<BlackCard> BlackCards { get; init; } = [];
    
    public List<WhiteCard> PlayedCards { get; init; } = [];
    
    public static readonly CardsAgainstHumanityPlayer Null = new CardsAgainstHumanityPlayer
    {
        Id = Guid.Empty,
        Name = "Ing. Kognito"
    };

    public bool TryPlayCards(WhiteCard[] cards)
    {
        var playedCards = new List<WhiteCard>();
        foreach (var card in cards)
        {
            var existing = WhiteCards.FirstOrDefault(c => string.Equals(c.Text, card.Text));
            if (existing == null)
            {
                return false;
            }
            playedCards.Add(existing);
        }
        
        WhiteCards.RemoveAll(playedCards);
        PlayedCards.AddRange(playedCards);

        return true;
    }

    public bool HasPlayedCards(List<WhiteCard> cards)
    {
        return cards.All(card => PlayedCards.Any(c => string.Equals(c.Text, card.Text)));
    }
}