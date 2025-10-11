using Deckster.Core.Games.Common;

namespace Deckster.Games.TruthOrTrump
{
    public class TruthOrTrumpPlayer
    {
        public Guid Id { get; init; }
        public string Name { get; init; } = "";
        public Card? ChosenCard { get; set; } = null;
        public List<Card> Hand { get; init; } = new();
        public Card? LastPlayedCard { get; set; }
        public int LastClaimedRank { get; set; }
        
        public static readonly TruthOrTrumpPlayer Null = new()
        {
            Id = Guid.Empty,
            Name = "Ing. Kognito"
        };

        public bool HasCard(Card card) => Hand.Contains(card);
        public bool IsStillPlaying() => !HasLost && !HasWon;
        public int Score { get; set; }
        public bool HasChallengedClaim { get; set; }
        public bool HasLost => Score <= TruthOrTrumpGame.LosingScore;
        public bool HasWon => Score >= TruthOrTrumpGame.WinningScore;
    }
}
