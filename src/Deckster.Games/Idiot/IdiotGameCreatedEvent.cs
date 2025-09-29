using Deckster.Core.Games.Common;

namespace Deckster.Games.Idiot;

public class IdiotGameCreatedEvent : GameCreatedEvent
{
    public required List<PlayerData> Players { get; init; }
    public required List<Card> Deck { get; init; }
}