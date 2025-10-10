using Deckster.Core.Collections;
using Deckster.Core.Games.CardsAgainstHumanity;
using Deckster.Games.CardsAgainstHumanity;

namespace Deckster.Server.Games.CardsAgainstHumanity;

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
            InitialSeed = new Random().Next(0, int.MaxValue),
            Id = Guid.NewGuid(),
            Name = host.Name,
            Players = host.GetPlayers(),
            StartedTime = DateTimeOffset.UtcNow,
            BlackCards = CardsAgainstHumanityResources.BlackCards.ToList().KnuthShuffle(),
            WhiteCards = CardsAgainstHumanityResources.WhiteCards.ToList().KnuthShuffle()
        };
        var game = Create(created);
        return (game, created);
    }
    
    public Task Apply(PlayWhiteCardsRequest @event, CardsAgainstHumanityGame game) => game.PlayWhiteCards(@event);
    public Task Apply(PickFunniestCardsRequest @event, CardsAgainstHumanityGame game) => game.PickFunniestCards(@event);
}