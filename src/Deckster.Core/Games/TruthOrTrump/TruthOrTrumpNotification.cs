using Deckster.Core.Games.Common;
using Deckster.Core.Protocol;

namespace Deckster.Core.Games.TruthOrTrump
{
    public class PlayerPutCardNotification : DecksterNotification
    {
        public Guid PlayerId { get; set; }
        public Card Card { get; set; }
    }

    public class PlayerPlayedCardNotification : DecksterNotification
    {
        public Guid PlayerId { get; set; }
        public int ClaimedRank { get; set; }
    }

    public class PlayerDrewCardNotification : DecksterNotification
    {
        public Guid PlayerId { get; set; }
    }

    public class PlayerPassedNotification : DecksterNotification
    {
        public Guid PlayerId { get; set; }
    }

    public class PlayerClaimedCardNotification : DecksterNotification
    {
        public Guid PlayerId { get; set; }
        public Card ClaimedCard { get; set; }
    }

    public class PlayerChallengedNotification : DecksterNotification
    {
        public Guid ChallengerId { get; set; }
        public Guid ChallengeeId { get; set; }
        public bool WasSuccessful { get; set; }
        public Card ActualCard { get; set; }
        public int ClaimedRank { get; set; }
    }

    public class DrawPhaseCompletedNotification : DecksterNotification
    {
    }
    
    public class ItsYourTurnNotification : DecksterNotification
    {
        public PlayerViewOfGame PlayerViewOfGame { get; init; } = new();
    }

    public class ItsPlayersTurnNotification : DecksterNotification
    {
        public Guid PlayerId { get; init; }
    }

    public class ItsYourTurnToChallengeNotification : DecksterNotification
    {
        public PlayerViewOfGame PlayerViewOfGame { get; init; } = new();
        public Guid LastPlayerId { get; init; }
        public int ClaimedRank { get; init; }
    }

    public class ItsPlayersTurnToChallengeNotification : DecksterNotification
    {
        public Guid PlayerId { get; init; }
        public Guid LastPlayerId { get; init; }
        public int ClaimedRank { get; init; }
    }

    public class GameStartedNotification : DecksterNotification
    {
        public Guid GameId { get; init; }
        public PlayerViewOfGame PlayerViewOfGame { get; init; } = new();
    }

    public class GameEndedNotification : DecksterNotification
    {
        public required List<PlayerData> Players { get; init; }
        public Guid WinnerId { get; set; }
        public required string WinnerName { get; set; }
    }

    public class PlayerIsDoneNotification : DecksterNotification
    {
        public Guid PlayerId { get; init; }
    }

    public class PlayerEliminatedNotification : DecksterNotification
    {
        public Guid PlayerId { get; init; }
        public string PlayerName { get; init; } = "";
        public int FinalScore { get; init; }
    }
}
