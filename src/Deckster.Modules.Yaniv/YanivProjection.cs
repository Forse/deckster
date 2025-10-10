using Deckster.Core.Games.Yaniv;
using Deckster.Games;
using Deckster.Games.Yaniv;
using Deckster.Server.Games;

namespace Deckster.Modules.Yaniv;

public class YanivProjection : GameProjection<YanivGame>
{
    public YanivGame Create(YanivGameCreatedEvent created)
    {
        var game = YanivGame.Instantiate(created);
        game.Deal();
        return game;
    }

    public override (YanivGame game, object startEvent) Create(IGameHost host)
    {
        var createdEvent = new YanivGameCreatedEvent
        {
            Id = Guid.NewGuid(),
            Name = host.Name,
            Deck = Decks.Standard().WithJokers(2).KnuthShuffle(new Random().Next(0, int.MaxValue)),
            Players = host.GetPlayers()
        };
        var game = Create(createdEvent);
        return (game, createdEvent);
    }

    public Task Apply(PutCardsRequest @event, YanivGame game) => game.PutCards(@event);
    public Task Apply(CallYanivRequest @event, YanivGame game) => game.CallYaniv(@event);
}
