using Deckster.Core.Collections;
using Deckster.Core.Games.Common;
using Deckster.Core.Games.TruthOrTrump;
using Deckster.Games.CrazyEights;
using System.Diagnostics.CodeAnalysis;

namespace Deckster.Games.TruthOrTrump
{
    public class TruthOrTrumpGame : GameObject
    {
        public event NotifyPlayer<GameStartedNotification>? GameStarted;
        public event NotifyAll<PlayerDrewCardNotification>? PlayerDrewCard;
        public event NotifyPlayer<ItsYourTurnNotification>? ItsYourTurn;
        public event NotifyAll<ItsPlayersTurnNotification>? ItsPlayersTurn;
        public event NotifyAll<PlayerChallengedNotification>? PlayerChallenged;

        public List<Card> Deck { get; init; } = [];
        public List<Card> StockPile { get; set; } = new();
        public int CardsDrawn { get; set; } = 0;

        public List<TruthOrTrumpPlayer> Players { get; init; } = [];
        public int CurrentPlayerIndex { get; set; } = 0;
        public TruthOrTrumpPlayer CurrentPlayer => Players[CurrentPlayerIndex];

        public override async Task StartAsync()
        {
            foreach (var player in Players)
            {
                await GameStarted.InvokeOrDefault(player.Id, () => new GameStartedNotification
                {
                    GameId = Id,
                    PlayerViewOfGame = GetPlayerView(player)
                });
            }

            var current = CurrentPlayer;
            await ItsYourTurn.InvokeOrDefault(current.Id, () => new ItsYourTurnNotification
            {
                PlayerViewOfGame = GetPlayerView(current)
            });
            await ItsPlayersTurn.InvokeOrDefault(() => new ItsPlayersTurnNotification { PlayerId = current.Id });
        }


        public async Task<ChallengeResponse> Challenge(ChallengeRequest request)
        {
            IncrementSeed();
            var playerId = request.PlayerId;
            var success = false;
            ChallengeResponse response;
            if (request.Card.Suit == CurrentPlayer.Card?.Suit && request.Card.Rank == CurrentPlayer.Card?.Rank)
            {
                // Challenged player was telling the truth
                CurrentPlayer.Score++;
                success = false;
            }
            else
            {
                // Challenged player was bluffing
                var challenger = Players.FirstOrDefault(p => p.Id == playerId);
                if (challenger != null)
                {
                    challenger.Score++;
                    success = true;
                }
            }

            response = new ChallengeResponse(success);

            await RespondAsync(playerId, response);

            await PlayerChallenged.InvokeOrDefault(new PlayerChallengedNotification
            {
                ChallengerId = playerId,
                ChallengeeId = CurrentPlayer.Id,
                WasSuccessful = success
            });

            return response;
        }

        public async Task<CardResponse> DrawCard(DrawCardRequest request)
        {
            IncrementSeed();
            var playerId = request.PlayerId;
            CardResponse response;
            if (!TryGetCurrentPlayer(playerId, out var player))
            {
                response = new CardResponse { Error = "It is not your turn" };
                await RespondAsync(playerId, response);
                return response;
            }

            if (StockPile.Count == 0)
            {
                response = new CardResponse { Error = "Stock pile is empty" };
                await RespondAsync(playerId, response);
                return response;
            }
            var card = StockPile.Pop();
            player.Card = card;
            CardsDrawn++;

            response = new CardResponse(card);
            await RespondAsync(playerId, response);

            await PlayerDrewCard.InvokeOrDefault(new PlayerDrewCardNotification
            {
                PlayerId = playerId
            });
            return response;
        }

        public static TruthOrTrumpGame InitiateGame(TruthOrTrumpGameStartedEvent created)
        {
            var game = new TruthOrTrumpGame
            {
                Id = created.Id,
                Name = created.Name,
                Deck = created.Deck,
                Players = [.. created.Players.Select(p => new TruthOrTrumpPlayer
                {
                    Id = p.Id,
                    Name = p.Name
                })],
                StockPile = created.Deck.KnuthShuffle(created.InitialSeed),
                Seed = created.InitialSeed,
                StartedTime = created.StartedTime
            };

            game.ResetGame();

            return game;
        }

        private void ResetGame()
        {
            foreach (var player in Players)
            {
                player.Card = null;
            }

            CurrentPlayerIndex = new Random(Seed).Next(0, Players.Count);
            var currentPlayer = Players[CurrentPlayerIndex];
            currentPlayer.Card = StockPile.Pop();
        }
        protected override GameState GetState()
        {
            return Players.Count(p => p.IsStillPlaying()) > 1 ? GameState.Running : GameState.Finished;
        }

        private PlayerViewOfGame GetPlayerView(TruthOrTrumpPlayer player)
        {
            return new PlayerViewOfGame
            {
                CurrentCard = player.Card,
                Score = player.Score,
                OtherPlayers = Players.Where(p => p.Id != player.Id).Select(ToOtherPlayer).ToList(),
                HasAnyChallengedClaim = Players.Any(p => p.HasChallengedClaim && p.Id != player.Id),
            };
        }

        private static OtherTruthOrTrumpPlayer ToOtherPlayer(TruthOrTrumpPlayer p)
        {
            return new OtherTruthOrTrumpPlayer
            {
                PlayerId = p.Id,
                PlayerName = p.Name,
                Score = p.Score,
                HasChallengedClaim = p.HasChallengedClaim
            };
        }



        private bool TryGetCurrentPlayer(Guid playerId, [MaybeNullWhen(false)] out TruthOrTrumpPlayer player)
        {
            var p = CurrentPlayer;
            if (p.Id != playerId)
            {
                player = default;
                return false;
            }

            player = p;
            return true;
        }
    }
}
