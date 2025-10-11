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
        public Card? CurrentCard { get; set; }
        public int Score { get; init; }
        public List<OtherTruthOrTrumpPlayer> OtherPlayers { get; init; } = [];
        public bool HasAnyChallengedClaim { get; set; }
    }
}
