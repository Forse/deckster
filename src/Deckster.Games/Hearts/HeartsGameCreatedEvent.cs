using Deckster.Core.Games.Common;

namespace Deckster.Games.Hearts;

public class HeartsGameCreatedEvent : GameCreatedEvent
{
    public required List<PlayerData> Players { get; init; }
    public required List<Card> Deck { get; init; }
}
