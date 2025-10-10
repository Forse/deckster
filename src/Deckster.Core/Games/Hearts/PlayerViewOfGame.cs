using Deckster.Core.Games.Common;
using Deckster.Core.Protocol;

namespace Deckster.Core.Games.Hearts;

public class PlayerViewOfGame : DecksterResponse
{
    public List<Card> Cards { get; init; } = [];
    public List<OtherHeartsPlayer> OtherPlayers { get; init; } = [];
    public int RoundNumber { get; init; }
    public PassDirection PassDirection { get; init; }
    public bool HasPassed { get; init; }
    public List<CardPlay> CurrentTrick { get; init; } = [];
    public int TotalScore { get; init; }
    public int RoundScore { get; init; }
    public bool HeartsAreBroken { get; init; }
    public bool IsMyTurn { get; init; }

    public PlayerViewOfGame()
    {
    }

    public PlayerViewOfGame(string error)
    {
        Error = error;
    }
}

public class OtherHeartsPlayer
{
    public Guid PlayerId { get; init; }
    public required string Name { get; init; }
    public int NumberOfCards { get; init; }
    public int TotalScore { get; init; }
    public int RoundScore { get; init; }
    public Card? PlayedCard { get; init; }
}

public class CardPlay
{
    public Guid PlayerId { get; init; }
    public required string PlayerName { get; init; }
    public required Card Card { get; init; }
}

public enum PassDirection
{
    None,
    Left,
    Right,
    Across
}
