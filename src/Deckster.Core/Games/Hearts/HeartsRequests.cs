using Deckster.Core.Games.Common;
using Deckster.Core.Protocol;

namespace Deckster.Core.Games.Hearts;

public class ExchangeCardsRequest : DecksterRequest
{
    public List<Card> Cards { get; init; } = [];
}

public class ExchangeCardsResponse : DecksterResponse;

public class PutCardRequest : DecksterRequest
{
    public required Card Card { get; init; }
}

public class PutCardResponse : DecksterResponse
{
    public PlayerViewOfGame? PlayerViewOfGame { get; init; }
}