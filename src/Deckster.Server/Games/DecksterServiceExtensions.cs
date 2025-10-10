using Microsoft.Extensions.DependencyInjection;

namespace Deckster.Server.Games;

public static class DecksterServiceExtensions
{
    public static IServiceCollection AddDeckster(this IServiceCollection services)
    {
        services.AddSingleton<GameHostRegistry>();
        return services;
    }
}