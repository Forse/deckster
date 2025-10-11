using Deckster.Core.Games.CardsAgainstHumanity;
using Deckster.Core.Games.Common;

namespace Deckster.Games.CardsAgainstHumanity;

public class CardsAgainstHumanityCreatedEvent : GameCreatedEvent
{
    public List<PlayerData> Players { get; init; } = [];
    public List<BlackCard> BlackCards { get; init; } = [];
    public List<WhiteCard> WhiteCards { get; init; } = [];
}