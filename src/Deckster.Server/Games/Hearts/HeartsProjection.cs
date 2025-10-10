using Deckster.Core.Games.Hearts;
using Deckster.Games;
using Deckster.Games.Hearts;

namespace Deckster.Server.Games.Hearts;

public class HeartsProjection : GameProjection<HeartsGame>
{
    public HeartsGame Create(HeartsGameCreatedEvent created)
    {
        var game = HeartsGame.Instantiate(created);
        return game;
    }

    public override (HeartsGame game, object startEvent) Create(IGameHost host)
    {
        var startEvent = new HeartsGameCreatedEvent
        {
            Id = Guid.NewGuid(),
            Name = host.Name,
            Players = host.GetPlayers(),
            Deck = Decks.Standard().KnuthShuffle(new Random().Next(0, int.MaxValue)),
            InitialSeed = new Random().Next(0, int.MaxValue),
            StartedTime = DateTimeOffset.UtcNow
        };
        var game = Create(startEvent);
        return (game, startEvent);
    }

    public Task Apply(PassCardsRequest @event, HeartsGame game) => game.PassCards(@event);
    public Task Apply(PlayCardRequest @event, HeartsGame game) => game.PlayCard(@event);
}
