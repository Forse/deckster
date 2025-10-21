using Deckster.Core.Collections;
using Deckster.Core.Games.Common;
using Deckster.Core.Games.Hearts;
using Deckster.Games.Hearts;

namespace Deckster.Server.Games.Hearts;

public sealed class HeartsGameProjection : GameProjection<HeartsGame>
{
    public override (HeartsGame game, object startEvent) Create(IGameHost host)
    {
        var created = new HeartsGameCreatedEvent
        {
            Id          = Guid.NewGuid(),
            Name        = host.Name,
            Players     = host.GetPlayers(),
            Deck        = Decks.Standard().KnuthShuffle(new Random().Next(0, int.MaxValue)),
            InitialSeed = new Random().Next(0, int.MaxValue),
            StartedTime = DateTimeOffset.UtcNow
        };

        var game = new HeartsGame
        {
            Id = created.Id,
            Name = created.Name,
            StartedTime = created.StartedTime,
            Seed = created.InitialSeed,
            Deck = new Stack<Card>(created.Deck),
            Players = created.Players.Select(p => new HeartsGamePlayer
            {
                Id = p.Id,
                Name = p.Name
            }).ToList()
        };
        
        game.DealCards();
        
        return (game, created);
    }

    public Task Apply(ExchangeCardsRequest request, HeartsGame game) => game.ExchangeCardsAsync(request);
    public Task Apply(PutCardRequest request, HeartsGame game) => game.PutCardAsync(request);
}