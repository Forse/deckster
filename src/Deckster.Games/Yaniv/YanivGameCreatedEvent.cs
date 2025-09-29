using Deckster.Core.Games.Common;

namespace Deckster.Games.Yaniv;

public class YanivGameCreatedEvent : GameCreatedEvent
{
    public required List<Card> Deck { get; init; }
    public List<PlayerData> Players { get; init; } = [];
}