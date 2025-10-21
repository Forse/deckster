using Deckster.Core.Games.CardsAgainstHumanity;
using Deckster.Server.Games.Common.Fakes;

namespace Deckster.Server.Games.CardsAgainstHumanity;

public static class CardsAgainstHumanityResources
{
    public static BlackCard[] BlackCards { get; }
    public static WhiteCard[] WhiteCards { get; }

    static CardsAgainstHumanityResources()
    {
        BlackCards = EmbeddedResources.ReadLines("black_cards.txt")
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .Distinct()
            .Select((l, i) => new BlackCard(i, l))
            .ToArray();
        
        WhiteCards = EmbeddedResources.ReadLines("white_cards.txt")
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .Distinct()
            .Select((l, i) => new WhiteCard(i, l.TrimEnd('.')))
            .ToArray();
    }
}