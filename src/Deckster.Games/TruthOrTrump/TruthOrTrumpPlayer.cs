using Deckster.Core.Games.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Deckster.Games.TruthOrTrump
{
    public class TruthOrTrumpPlayer
    {
        public Guid Id { get; init; }
        public string Name { get; init; } = "";
        public Card? Card { get; set; } = null;
        public static readonly TruthOrTrumpPlayer Null = new()
        {
            Id = Guid.Empty,
            Name = "Ing. Kognito"
        };

        public bool HasCard(Card card) => Card?.Rank == card.Rank && Card?.Suit == card.Suit;
        public bool IsStillPlaying() => Card != null;
        public int Score { get; set; }
        public bool HasChallengedClaim { get; set; }
        public bool HasLost => Score <= -10;
        public bool HasWon => Score >= 10;
    }
}
