using Deckster.Core.Games.CardsAgainstHumanity;

namespace Deckster.CardsAgainstHumanity.SampleClient;

public class JudgeResult
{
    public int SelectedIndex { get; init; }
    public string? Reasoning { get; init; }
}

public class SelectionResult
{
    public List<WhiteCard> SelectedCards { get; init; } = new();
    public string? Reasoning { get; init; }
}