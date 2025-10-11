using Deckster.Core.Games.CardsAgainstHumanity;
using Deckster.Core.Games.Common;

namespace Deckster.Games.CardsAgainstHumanity;

public class CardsAgainstHumanityCreatedEvent : GameCreatedEvent
{
    private readonly List<WhiteCard> _whiteCards = [];
    public List<PlayerData> Players { get; init; } = [];
    public List<BlackCard> BlackCards { get; init; } = [];

    public List<WhiteCard> WhiteCards
    {
        get => _whiteCards;
        init
        {
            _whiteCards = value;
        }
    }
}