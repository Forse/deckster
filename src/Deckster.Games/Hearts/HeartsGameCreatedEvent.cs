using Deckster.Core.Games.Common;

namespace Deckster.Games.Hearts;

public class HeartsGameCreatedEvent : GameCreatedEvent
{
    public List<PlayerData> Players { get; init; } = [];
    public List<Card> Deck { get; init; } = [];
}