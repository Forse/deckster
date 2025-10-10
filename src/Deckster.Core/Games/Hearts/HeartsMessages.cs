using Deckster.Core.Games.Common;
using Deckster.Core.Protocol;

namespace Deckster.Core.Games.Hearts;

public class PassCardsRequest : DecksterRequest
{
    public required List<Card> Cards { get; set; }
}

public class PlayCardRequest : DecksterRequest
{
    public required Card Card { get; set; }
}

public class PassCardsResponse : DecksterResponse
{
    public List<Card> ReceivedCards { get; init; } = [];
}
