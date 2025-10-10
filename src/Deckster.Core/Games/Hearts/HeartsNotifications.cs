using Deckster.Core.Games.Common;
using Deckster.Core.Protocol;

namespace Deckster.Core.Games.Hearts;

public class GameStartedNotification : DecksterNotification
{
    public Guid GameId { get; init; }
    public PlayerViewOfGame PlayerViewOfGame { get; init; } = new();
}

public class PassingPhaseStartedNotification : DecksterNotification
{
    public PassDirection PassDirection { get; init; }
}

public class AllPlayersPassedNotification : DecksterNotification
{
    public List<Card> ReceivedCards { get; init; } = [];
}

public class PlayerPassedCardsNotification : DecksterNotification
{
    public Guid PlayerId { get; init; }
}

public class ItsYourTurnNotification : DecksterNotification
{
    public PlayerViewOfGame PlayerViewOfGame { get; init; } = new();
}

public class ItsPlayersTurnNotification : DecksterNotification
{
    public Guid PlayerId { get; init; }
}

public class PlayerPlayedCardNotification : DecksterNotification
{
    public Guid PlayerId { get; init; }
    public required Card Card { get; init; }
}

public class TrickCompletedNotification : DecksterNotification
{
    public Guid WinnerId { get; init; }
    public required string WinnerName { get; init; }
    public List<CardPlay> TrickCards { get; init; } = [];
    public int Points { get; init; }
}

public class RoundEndedNotification : DecksterNotification
{
    public required List<PlayerScore> Scores { get; init; }
    public Guid? MoonShooterId { get; init; }
    public string? MoonShooterName { get; init; }
}

public class GameEndedNotification : DecksterNotification
{
    public required List<PlayerScore> FinalScores { get; init; }
    public Guid WinnerId { get; init; }
    public required string WinnerName { get; init; }
}

public class HeartsAreBrokenNotification : DecksterNotification;

public class PlayerScore
{
    public Guid PlayerId { get; init; }
    public required string PlayerName { get; init; }
    public int RoundScore { get; init; }
    public int TotalScore { get; init; }
}
