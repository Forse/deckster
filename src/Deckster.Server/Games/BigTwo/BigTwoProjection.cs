using Deckster.Core.Games.BigTwo;
using Deckster.Games;
using Deckster.Games.BigTwo;
using Deckster.Server.Games;

namespace Deckster.Server.Games.BigTwo;

public class BigTwoProjection : GameProjection<BigTwoGame>
{
    public BigTwoGame Create(BigTwoGameCreatedEvent created)
    {
        return BigTwoGame.Instantiate(created);
    }

    public override (BigTwoGame game, object startEvent) Create(IGameHost host)
    {
        var startEvent = new BigTwoGameCreatedEvent
        {
            Id = Guid.NewGuid(),
            Name = host.Name,
            Players = host.GetPlayers(),
            Deck = Decks.Standard(),
            InitialSeed = new Random().Next(0, int.MaxValue)
        };

        var game = Create(startEvent);
        return (game, startEvent);
    }

    public Task Apply(PlayCardsRequest @event, BigTwoGame game) => game.PlayCards(@event);
    public Task Apply(PassRequest @event, BigTwoGame game) => game.Pass(@event);
}
