using Deckster.Core.Serialization;

namespace Deckster.Games.CodeGeneration.Meta;

public class MessageMeta
{
    public required string Name { get; init; }
    public required string Type { get; init; }

    public override string ToString()
    {
        return Name;
    }

    public static MessageMeta ForType(Type type)
    {
        return new MessageMeta
        {
            Name = type.Name,
            Type = type.GetGameNamespacedName()
        };
    }
}