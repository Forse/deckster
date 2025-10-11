using Deckster.Core.Games.TruthOrTrump;
using Deckster.Games;
using Deckster.Games.TruthOrTrump;

namespace Deckster.Server.Games.TruthOrTrump
{
    public class TruthOrTrumpProjection : GameProjection<TruthOrTrumpGame>
    {
        public override (TruthOrTrumpGame game, object startEvent) Create(IGameHost host)
        {
            var startEvent = new TruthOrTrumpGameStartedEvent
            {
                Id = Guid.NewGuid(),
                Name = host.Name,
                Players = host.GetPlayers(),
                Deck = Decks.Standard().KnuthShuffle(new Random().Next(0, int.MaxValue)),
                InitialSeed = new Random().Next(0, int.MaxValue),
                StartedTime = DateTimeOffset.UtcNow
            };

            var game = TruthOrTrumpGame.InitiateGame(startEvent);
            return (game, startEvent);
        }

        public async Task Apply(DrawCardRequest @event, TruthOrTrumpGame game) => await game.DrawCard(@event);
        public async Task Apply(ChallengeRequest @event, TruthOrTrumpGame game) => await game.Challenge(@event);

    }

}
