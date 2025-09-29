namespace Deckster.Core.Games.CrazyEights;

public class OtherCrazyEightsPlayer
{
    public Guid PlayerId { get; init; }
    public required string Name { get; init; }
    public int NumberOfCards { get; init; }
}