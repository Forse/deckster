using Deckster.Core.Games.Common;

namespace Deckster.Modules.Bullshit.Bots;

public class OtherPlayer
{
    public Guid Id { get; init; }
    public required string Name { get; init; }
    public List<Card> KnownCards { get; init; } = [];
    public int CardCount { get; set; }

    public override string ToString() => $"{Name} ({Id})";
}
