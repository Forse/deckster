using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using Deckster.Client.Games;

namespace Deckster.Client.Modules;

public interface IGameClientModule
{
    void Register(GameClientModuleBuilder builder);
}

public sealed class GameClientModuleBuilder
{
    private static readonly StringComparer KeyComparer = StringComparer.OrdinalIgnoreCase;
    private readonly List<GameClientDescriptor> _descriptors = new();

    public IReadOnlyCollection<GameClientDescriptor> Descriptors => _descriptors;

    public void Add<TClient>(string gameKey, string displayName, Func<DecksterClient, GameApi<TClient>> factory)
        where TClient : class, IGameClient
    {
        if (string.IsNullOrWhiteSpace(gameKey))
        {
            throw new ArgumentException("Game key must be provided", nameof(gameKey));
        }

        if (factory is null)
        {
            throw new ArgumentNullException(nameof(factory));
        }

        displayName ??= gameKey.Trim();
        var normalizedKey = Normalize(gameKey);

        if (_descriptors.Any(d => KeyComparer.Equals(d.Key, normalizedKey)))
        {
            throw new InvalidOperationException($"Game key '{gameKey}' is already registered in this module.");
        }

        _descriptors.Add(new GameClientDescriptor(normalizedKey, displayName, typeof(TClient), client => factory(client)));
    }

    private static string Normalize(string value) => value.Trim().ToLowerInvariant();
}

public sealed class GameClientDescriptor
{
    private readonly Func<DecksterClient, object> _factory;

    internal GameClientDescriptor(string key, string displayName, Type clientType, Func<DecksterClient, object> factory)
    {
        Key = key;
        DisplayName = displayName;
        ClientType = clientType;
        _factory = factory;
    }

    public string Key { get; }
    public string DisplayName { get; }
    public Type ClientType { get; }

    public object Create(DecksterClient client)
    {
        if (client == null)
        {
            throw new ArgumentNullException(nameof(client));
        }

        return _factory(client);
    }

    public GameApi<TClient> Create<TClient>(DecksterClient client)
        where TClient : class, IGameClient
    {
        if (client == null)
        {
            throw new ArgumentNullException(nameof(client));
        }

        if (_factory(client) is GameApi<TClient> typed)
        {
            return typed;
        }

        throw new InvalidCastException($"Game '{Key}' produces '{ClientType.Name}' but was requested as '{typeof(TClient).Name}'.");
    }
}

public static class GameClientModuleRegistry
{
    private static Lazy<Dictionary<string, GameClientDescriptor>> _cache =
        new(() => DiscoverInternal(AppDomain.CurrentDomain.GetAssemblies()));

    public static IReadOnlyCollection<GameClientDescriptor> Descriptors => _cache.Value.Values;

    public static IReadOnlyCollection<GameClientDescriptor> DiscoverAll(params Assembly[] assemblies)
    {
        if (assemblies.Length == 0)
        {
            return Descriptors;
        }

    return DiscoverInternal(assemblies).Values;
    }

    public static bool TryGet(string gameKey, out GameClientDescriptor? descriptor)
    {
        if (string.IsNullOrWhiteSpace(gameKey))
        {
            descriptor = null!;
            return false;
        }

    return _cache.Value.TryGetValue(Normalize(gameKey), out descriptor);
    }

    public static void Reset()
    {
        Interlocked.Exchange(ref _cache, new Lazy<Dictionary<string, GameClientDescriptor>>(
            () => DiscoverInternal(AppDomain.CurrentDomain.GetAssemblies())));
    }

    private static Dictionary<string, GameClientDescriptor> DiscoverInternal(IEnumerable<Assembly> assemblies)
    {
    var descriptors = new Dictionary<string, GameClientDescriptor>(StringComparer.OrdinalIgnoreCase);

        foreach (var assembly in assemblies)
        {
            foreach (var module in CreateModules(assembly))
            {
                var builder = new GameClientModuleBuilder();
                module.Register(builder);

                foreach (var descriptor in builder.Descriptors)
                {
                    descriptors.TryAdd(descriptor.Key, descriptor);
                }
            }
        }

        return descriptors;
    }

    private static IEnumerable<IGameClientModule> CreateModules(Assembly assembly)
    {
        foreach (var type in GetTypesSafe(assembly))
        {
            if (type == null || type.IsAbstract || type.IsInterface)
            {
                continue;
            }

            if (!typeof(IGameClientModule).IsAssignableFrom(type))
            {
                continue;
            }

            if (Activator.CreateInstance(type) is IGameClientModule module)
            {
                yield return module;
            }
        }
    }

    private static IEnumerable<Type?> GetTypesSafe(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException e)
        {
            return e.Types;
        }
    }

    private static string Normalize(string value) => value.Trim().ToLowerInvariant();
}

public static class DecksterClientModuleExtensions
{
    public static IReadOnlyCollection<GameClientDescriptor> GetAvailableGames(this DecksterClient client)
    {
        return GameClientModuleRegistry.Descriptors;
    }

    public static bool TryCreateGameApi<TClient>(this DecksterClient client, string gameKey, out GameApi<TClient> api)
        where TClient : class, IGameClient
    {
        if (GameClientModuleRegistry.TryGet(gameKey, out var descriptor) && descriptor is { } actual)
        {
            var instance = actual.Create(client);
            if (instance is GameApi<TClient> typed)
            {
                api = typed;
                return true;
            }
        }

        api = null!;
        return false;
    }

    public static GameApi<TClient> CreateGameApi<TClient>(this DecksterClient client, string gameKey)
        where TClient : class, IGameClient
    {
        if (TryCreateGameApi<TClient>(client, gameKey, out var api))
        {
            return api;
        }

        throw new InvalidOperationException($"No game client registered for '{gameKey}'.");
    }
}
