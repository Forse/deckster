using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Deckster.Core.Games.TruthOrTrump
{
    public class OtherTruthOrTrumpPlayer
    {
        public Guid PlayerId { get; set; }
        public string PlayerName { get; set; } = string.Empty;
        public bool HasChallengedClaim { get; set; }
        public int Score { get; set; }
        public bool IsEliminated { get; set; }
    }
}
