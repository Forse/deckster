using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace Deckster.Games.CodeGeneration.Meta;

public class GameMeta
{
    public required string Name { get; init; }
    public required List<NotificationMeta> Notifications { get; init; }
    public required List<MethodMeta> Methods { get; init; }

    public IEnumerable<MessageMeta> AllMessages =>
    [
        ..Notifications.Select(x => x.Message),
        ..Methods.Select(x => x.ReturnType),
        ..Methods.SelectMany(x => x.Parameters).Select(x => x.Type)
    ];
    
    
    public static bool TryGetFor(Type type, [MaybeNullWhen(false)] out GameMeta meta)
    {
        meta = null;
        if (!type.InheritsFrom<GameObject>())
        {
            return false;
        }

        var methods = new List<MethodMeta>();
        foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance).Where(m => !m.IsSpecialName))
        {
            if (method.TryGetGameMethod(out var gameMethod))
            {
                methods.Add(gameMethod);
            }
        }

        var notifications = new List<NotificationMeta>();
        foreach (var e in type.GetEvents())
        {
            if (e.TryGetNotification(out var notification))
            {
                notifications.Add(notification);
            }
        }
        
        meta = new GameMeta
        {
            Name = type.Name.Replace("Game", ""),
            Methods = methods,
            Notifications = notifications
        };

        return true;
    }
}

public class NotificationMeta
{
    public required string Name { get; init; }
    public required MessageMeta Message { get; init; }
}