namespace Deckster.Core.Games.Uno;

public class OtherUnoPlayer
{
    public Guid Id { get; init; }
    public required string Name { get; init; }
    public int NumberOfCards { get; init; }

    public override string ToString()
    {
        return Name;
    }
}