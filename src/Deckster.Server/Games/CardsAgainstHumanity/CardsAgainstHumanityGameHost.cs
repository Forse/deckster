using System.Diagnostics.CodeAnalysis;
using Deckster.Games.CardsAgainstHumanity;
using Deckster.Server.Data;

namespace Deckster.Server.Games.CardsAgainstHumanity;

public class CardsAgainstHumanityGameHost : StandardGameHost<CardsAgainstHumanityGame>
{
    public CardsAgainstHumanityGameHost(IRepo repo, ILoggerFactory loggerFactory) : base(repo, loggerFactory, new CardsAgainstHumanityProjection(), 10)
    {
    }

    public override string GameType => "CardsAgainstHumanity";
    
    public override bool TryAddBot([MaybeNullWhen(true)] out string error)
    {
        throw new NotImplementedException();
    }
}



public class CardsAgainstHumanityProjection : GameProjection<CardsAgainstHumanityGame>
{
    public CardsAgainstHumanityGame Create(CardsAgainstHumanityCreatedEvent created)
    {
        var game = CardsAgainstHumanityGame.Instantiate(created);
        return game;
    }
    
    public override (CardsAgainstHumanityGame game, object startEvent) Create(IGameHost host)
    {
        var created = new CardsAgainstHumanityCreatedEvent
        {
            Id = Guid.NewGuid(),
            Name = host.Name,
            Players = host.GetPlayers(),
            StartedTime = DateTimeOffset.UtcNow,

        };
        var game = Create(created);
        return (game, created);
    }
}