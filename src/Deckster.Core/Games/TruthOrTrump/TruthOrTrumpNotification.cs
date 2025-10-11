using Deckster.Core.Games.Common;
using Deckster.Core.Protocol;

namespace Deckster.Core.Games.TruthOrTrump
{
    public class PlayerPutCardNotification : DecksterNotification
    {
        public Guid PlayerId { get; set; }
        public Card Card { get; set; }
    }

    public class PlayerDrewCardNotification : DecksterNotification
    {
        public Guid PlayerId { get; set; }
    }
    public class PlayerChallengedNotification : DecksterNotification
    {
        public Guid ChallengerId { get; set; }
        public Guid ChallengeeId { get; set; }
        public bool WasSuccessful { get; set; }
    }
    public class ItsYourTurnNotification : DecksterNotification
    {
        public PlayerViewOfGame PlayerViewOfGame { get; init; } = new();
    }

    public class ItsPlayersTurnNotification : DecksterNotification
    {
        public Guid PlayerId { get; init; }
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
}
