using Deckster.Core.Protocol;

namespace Deckster.Core.Games.Hearts;

public class OtherHeartsPlayer
{
    public Guid PlayerId { get; init; }
    public required string Name { get; set; }
    public int NumberOfCards { get; init; }
    public int Points { get; set; }
}