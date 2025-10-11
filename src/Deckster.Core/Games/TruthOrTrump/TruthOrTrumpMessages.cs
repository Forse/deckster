using Deckster.Core.Games.Common;
using Deckster.Core.Protocol;

namespace Deckster.Core.Games.TruthOrTrump
{
    public class ClaimRequest : DecksterRequest
    {
        public Card Card { get; set; }
    }
    
    public class PlayCardRequest : DecksterRequest
    {
        public Card ActualCard { get; set; }
        public int ClaimedRank { get; set; }
    }
    
    public class DrawCardRequest : DecksterRequest;
    public class PassRequest : DecksterRequest;
    public class ChallengeRequest : DecksterRequest
    {
        public Card Card { get; set; }
    }
    public class ChallengeResponse : DecksterResponse
    {
        public bool Successful { get; init; }

        public ChallengeResponse()
        {

        }

        public ChallengeResponse(bool successful)
        {
            Successful = successful;
        }
    }
    public class CardResponse : DecksterResponse
    {
        public Card Card { get; init; }

        public CardResponse()
        {

        }

        public CardResponse(Card card)
        {
            Card = card;
        }
    }
}
