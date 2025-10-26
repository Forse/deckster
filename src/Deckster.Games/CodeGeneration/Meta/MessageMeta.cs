using System.Collections;
using System.Reflection;
using Deckster.Core.Serialization;

namespace Deckster.Games.CodeGeneration.Meta;

public class MessageMeta
{
    public required string Name { get; init; }
    public required string Type { get; init; }
    public MessageProperty[] Properties { get; init; } = [];

    public override string ToString()
    {
        return Name;
    }

    public static MessageMeta ForType(Type type)
    {
        return new MessageMeta
        {
            Name = type.Name,
            Type = type.GetGameNamespacedName(),
            Properties = type.GetProperties().Select(MessageProperty.ForPropertyInfo).ToArray()
        };
    }
}

public class MessageProperty
{
    public required string Name { get; init; }
    public required string Type { get; init; }
    
    public bool IsComplex { get; init; }
    public bool IsEnumerable { get; init; }
    public bool IsDictionary { get; init; }
    public bool IsPrimitive { get; init; }

    public static MessageProperty ForPropertyInfo(PropertyInfo info)
    {
        return new MessageProperty
        {
            Name      = info.Name,
            Type      = info.PropertyType.Name,
            IsComplex = info.PropertyType is { IsClass: true, IsArray: false, IsPrimitive: false } && info.PropertyType != typeof(string),
            IsEnumerable = typeof(IEnumerable).IsAssignableFrom(info.PropertyType) && info.PropertyType != typeof(string),
            IsDictionary = typeof(IDictionary).IsAssignableFrom(info.PropertyType),
            IsPrimitive = info.PropertyType is { IsPrimitive: true } or { IsValueType: true } || info.PropertyType == typeof(string)
        };
    }
}