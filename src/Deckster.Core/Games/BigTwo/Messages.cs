using Deckster.Core.Games.Common;
using Deckster.Core.Protocol;

namespace Deckster.Core.Games.BigTwo;

//Play 1, 2, 3, or 5 cards. 
public class PlayCardsRequest: DecksterRequest
{
    public List<Card> Cards { get; init; } = [];
}

public class PassRequest: DecksterRequest;

public class PlayerViewOfGame : DecksterResponse
{
    public List<Card> Cards { get; init; } = [];
    public int CurrentCardNumber { get; init; } // 1, 2, 3, 5
    public List<OtherBigTwoPlayer> OtherPlayers { get; init; } = [];
    
    public PlayerViewOfGame()
    {
        
    }
    
    public PlayerViewOfGame(string error)
    {
        Error = error;
    }
}

public class OtherBigTwoPlayer
{
    public Guid PlayerId { get; init; }
    public required string Name { get; init; }
    public int NumberOfCards { get; init; }
}