using Deckster.Core.Games.Common;
using Deckster.Core.Protocol;

namespace Deckster.Core.Games.Hearts;

public class PlayerViewOfGame : DecksterResponse
{
    public int TrickNumber { get; set; }
    public Suit? CurrentSuit { get; set; }
    public List<PlayedCard> Table { get; set; } = [];
    public List<Card> Hand { get; set; } = [];
    public int Points { get; set; }
    public bool HeartsAreBroken { get; set; }
    public required OtherHeartsPlayer Left { get; set; }
    public required OtherHeartsPlayer Above { get; set; }
    public required OtherHeartsPlayer Right { get; set; }

    public OtherHeartsPlayer? GetOtherPlayer(Guid id) =>
        Left.PlayerId == id    ? Left
        : Above.PlayerId == id ? Above
        : Right.PlayerId == id ? Right 
        : null;
}

public class PlayedCard
{
    public Guid PlayerId { get; set; }
    public Card Card { get; set; }
}