using Deckster.Core.Games.Common;
using Deckster.Core.Protocol;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Deckster.Core.Games.TruthOrTrump
{
    public class PlayerViewOfGame : DecksterResponse
    {
        public List<Card> Hand { get; init; } = [];
        public Card? CurrentCard { get; set; }
        public int Score { get; init; }
        public List<OtherTruthOrTrumpPlayer> OtherPlayers { get; init; } = [];
        public bool HasAnyChallengedClaim { get; set; }
        public bool WaitingForChallenges { get; set; }
        public int LastClaimedRank { get; set; }
        public int DiscardPileCount { get; set; }
        public int StockPileCount { get; set; }
        public bool IsYourTurnToChallenge { get; set; }
        public Guid LastPlayerId { get; set; }
        
        // TrumpPot properties
        public bool InTrumpPot { get; set; }
        public int TrumpPotSize { get; set; }
        public List<int> TrumpPotClaims { get; set; } = [];
    }
}
