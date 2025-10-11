using Deckster.Core.Collections;
using Deckster.Core.Games.Common;
using Deckster.Core.Games.TruthOrTrump;
using Deckster.Core.Protocol;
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
        public event NotifyPlayer<ItsYourTurnToChallengeNotification>? ItsYourTurnToChallenge;
        public event NotifyAll<ItsPlayersTurnToChallengeNotification>? ItsPlayersTurnToChallenge;
        public event NotifyAll<PlayerChallengedNotification>? PlayerChallenged;
        public event NotifyAll<PlayerPassedNotification>? PlayerPassed;
        public event NotifyAll<PlayerPlayedCardNotification>? PlayerPlayedCard;
        public event NotifyAll<PlayerEliminatedNotification>? PlayerEliminated;
        public event NotifyAll<DrawPhaseCompletedNotification>? DrawPhaseCompleted;
        public event NotifyAll<GameEndedNotification>? GameEnded;

        public List<Card> Deck { get; init; } = [];
        public List<Card> StockPile { get; set; } = new();
        public int CardsDrawn { get; set; } = 0;
        public int ChallengerIndex { get; set; } = -1;
        public const int HandSize = 5;
        public const int WinningScore = 10;
        public const int LosingScore = -10;
        
        // Scoring constants
        public const int TruthUnchallengedScore = 1;      // True declaration (not challenged) - Safe play
        public const int BluffUnchallengedScore = 2;      // False declaration (unchallenged) - Rewarded bluff
        public const int TruthChallengedWinnerScore = 2;  // True declaration (challenged) - Rewarded truth
        public const int TruthChallengedLoserScore = -2;  // Challenger loses when truth is challenged
        public const int BluffChallengedWinnerScore = 1;  // Challenger wins when bluff is caught
        public const int BluffChallengedLoserScore = -3;  // Bluffer loses when caught

        public bool WaitingForChallenges { get; set; } = false;
        public Guid LastPlayerId { get; set; } = Guid.Empty;
        public Card? LastActualCard { get; set; }
        public int LastClaimedRank { get; set; }
        public List<Card> DiscardPile { get; set; } = new();
        public int CurrentChallengerIndex { get; set; } = -1;
        public HashSet<Guid> PlayersWhoHavePassed { get; set; } = new();
        public Guid? PlayerWhoseTurnToChallenge { get; set; } = null;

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
            var challengerId = request.PlayerId;
            
            if (!WaitingForChallenges)
            {
                var errorResponse = new ChallengeResponse { Error = "No active play to challenge" };
                await RespondAsync(challengerId, errorResponse);
                return errorResponse;
            }

            if (PlayerWhoseTurnToChallenge != challengerId)
            {
                var errorResponse = new ChallengeResponse { Error = "It is not your turn to challenge" };
                await RespondAsync(challengerId, errorResponse);
                return errorResponse;
            }

            var challenger = Players.FirstOrDefault(p => p.Id == challengerId);
            var challengedPlayer = Players.FirstOrDefault(p => p.Id == LastPlayerId);
            
            if (challenger == null || challengedPlayer == null)
            {
                var errorResponse = new ChallengeResponse { Error = "Invalid challenge" };
                await RespondAsync(challengerId, errorResponse);
                return errorResponse;
            }

            // Stop accepting more challenges
            WaitingForChallenges = false;
            PlayerWhoseTurnToChallenge = null;

            // Check if the claim was truthful
            bool claimWasTruthful = LastActualCard?.Rank == LastClaimedRank;
            bool challengeSuccessful = !claimWasTruthful;

            ChallengeResponse response;
            if (challengeSuccessful)
            {
                challenger.Score += BluffChallengedWinnerScore;  
                challengedPlayer.Score += BluffChallengedLoserScore; 
                response = new ChallengeResponse(true);
            }
            else
            {
                challenger.Score += TruthChallengedLoserScore;  
                challengedPlayer.Score += TruthChallengedWinnerScore;  
                response = new ChallengeResponse(false);
            }


            await CheckForEliminations();

            if (LastActualCard.HasValue)
            {
                DiscardPile.Add(LastActualCard.Value);
            }

            await RespondAsync(challengerId, response);

            await PlayerChallenged.InvokeOrDefault(new PlayerChallengedNotification
            {
                ChallengerId = challengerId,
                ChallengeeId = LastPlayerId,
                WasSuccessful = challengeSuccessful,
                ActualCard = LastActualCard.GetValueOrDefault(),
                ClaimedRank = LastClaimedRank
            });

            PlayersWhoHavePassed.Clear();
            CurrentChallengerIndex = -1;
            LastPlayerId = Guid.Empty;
            LastActualCard = null;
            LastClaimedRank = 0;

            await DrawPhase();
            
            return response;
        }

        public async Task<EmptyResponse> PlayCard(PlayCardRequest request)
        {
            IncrementSeed();
            var playerId = request.PlayerId;
            var actualCard = request.ActualCard;
            var claimedRank = request.ClaimedRank;
            
            EmptyResponse response;
            if (!TryGetCurrentPlayer(playerId, out var player))
            {
                response = new EmptyResponse("It is not your turn");
                await RespondAsync(playerId, response);
                return response;
            }

            if (!player.HasCard(actualCard))
            {
                response = new EmptyResponse($"You don't have '{actualCard}'");
                await RespondAsync(playerId, response);
                return response;
            }

            player.Hand.Remove(actualCard);
            player.LastPlayedCard = actualCard;
            player.LastClaimedRank = claimedRank;
            
            LastPlayerId = playerId;
            LastActualCard = actualCard;
            LastClaimedRank = claimedRank;
            WaitingForChallenges = true;
            PlayersWhoHavePassed.Clear();
            
            await StartChallengePhase();
            
            response = EmptyResponse.Ok;
            await RespondAsync(playerId, response);

            await PlayerPlayedCard.InvokeOrDefault(new PlayerPlayedCardNotification
            {
                PlayerId = playerId,
                ClaimedRank = claimedRank
            });
            
            return response;
        }

        public async Task<EmptyResponse> Pass(PassRequest request)
        {
            IncrementSeed();
            var playerId = request.PlayerId;
            
            if (!WaitingForChallenges)
            {
                var errorResponse = new EmptyResponse("No active play to pass on");
                await RespondAsync(playerId, errorResponse);
                return errorResponse;
            }

            if (PlayerWhoseTurnToChallenge != playerId)
            {
                var errorResponse = new EmptyResponse("It is not your turn to pass or challenge");
                await RespondAsync(playerId, errorResponse);
                return errorResponse;
            }

            PlayersWhoHavePassed.Add(playerId);
            
            var response = EmptyResponse.Ok;
            await RespondAsync(playerId, response);

            await PlayerPassed.InvokeOrDefault(new PlayerPassedNotification
            {
                PlayerId = playerId
            });
            
            await MoveToNextChallengerOrEndChallenge();
            
            return response;
        }

        private async Task DrawPhase()
        {
            WaitingForChallenges = false;
            PlayerWhoseTurnToChallenge = null;
            
            if (LastPlayerId != Guid.Empty && LastActualCard.HasValue)
            {
                var player = Players.FirstOrDefault(p => p.Id == LastPlayerId);
                if (player != null)
                {
                    bool claimWasTruthful = LastActualCard?.Rank == LastClaimedRank;
                    if (claimWasTruthful)
                    {

                        player.Score += TruthUnchallengedScore;
                    }
                    else
                    {
                        player.Score += BluffUnchallengedScore;
                    }
                }
            }
            
            await CheckForEliminations();
            
            if (LastActualCard.HasValue && !DiscardPile.Contains(LastActualCard.Value))
            {
                DiscardPile.Add(LastActualCard.Value);
            }

            foreach (var player in Players)
            {
                while (player.Hand.Count < HandSize && StockPile.Count > 0)
                {
                    var drawnCard = StockPile.Pop();
                    player.Hand.Add(drawnCard);
                }
            }

            PlayersWhoHavePassed.Clear();
            CurrentChallengerIndex = -1;
            LastPlayerId = Guid.Empty;
            LastActualCard = null;
            LastClaimedRank = 0;

            await DrawPhaseCompleted.InvokeOrDefault(new DrawPhaseCompletedNotification());
            
            await MoveToNextPlayerAsync();
        }

        private async Task StartChallengePhase()
        {
            var lastPlayerIndex = Players.FindIndex(p => p.Id == LastPlayerId);
            
            // next player clockwise who is still playing
            CurrentChallengerIndex = (lastPlayerIndex + 1) % Players.Count;
            
            while ((Players[CurrentChallengerIndex].Id == LastPlayerId || !Players[CurrentChallengerIndex].IsStillPlaying()) 
                   && Players.Any(p => p.IsStillPlaying() && p.Id != LastPlayerId))
            {
                CurrentChallengerIndex = (CurrentChallengerIndex + 1) % Players.Count;
            }
            
            var eligibleChallengers = Players.Where(p => p.Id != LastPlayerId && p.IsStillPlaying()).ToList();
            if (eligibleChallengers.Count == 0)
            {
                await DrawPhase();
                return;
            }
            
            PlayerWhoseTurnToChallenge = Players[CurrentChallengerIndex].Id;
            
            await ItsYourTurnToChallenge.InvokeOrDefault(PlayerWhoseTurnToChallenge.Value, () => new ItsYourTurnToChallengeNotification
            {
                PlayerViewOfGame = GetPlayerView(Players[CurrentChallengerIndex]),
                LastPlayerId = LastPlayerId,
                ClaimedRank = LastClaimedRank
            });
            
            await ItsPlayersTurnToChallenge.InvokeOrDefault(() => new ItsPlayersTurnToChallengeNotification 
            { 
                PlayerId = PlayerWhoseTurnToChallenge.Value,
                LastPlayerId = LastPlayerId,
                ClaimedRank = LastClaimedRank
            });
        }

        private async Task MoveToNextChallengerOrEndChallenge()
        {
            var eligibleChallengers = Players.Where(p => p.Id != LastPlayerId && p.IsStillPlaying()).ToList();
            var allHavePassed = eligibleChallengers.All(p => PlayersWhoHavePassed.Contains(p.Id));
            
            if (allHavePassed)
            {
                WaitingForChallenges = false;
                PlayerWhoseTurnToChallenge = null;
                await DrawPhase();
                return;
            }

            // Clockwise challenge turn
            do
            {
                CurrentChallengerIndex = (CurrentChallengerIndex + 1) % Players.Count;
            } 
            while (Players[CurrentChallengerIndex].Id == LastPlayerId || 
                   !Players[CurrentChallengerIndex].IsStillPlaying() ||
                   PlayersWhoHavePassed.Contains(Players[CurrentChallengerIndex].Id));
            
            PlayerWhoseTurnToChallenge = Players[CurrentChallengerIndex].Id;
            
            await ItsYourTurnToChallenge.InvokeOrDefault(PlayerWhoseTurnToChallenge.Value, () => new ItsYourTurnToChallengeNotification
            {
                PlayerViewOfGame = GetPlayerView(Players[CurrentChallengerIndex]),
                LastPlayerId = LastPlayerId,
                ClaimedRank = LastClaimedRank
            });
            
            await ItsPlayersTurnToChallenge.InvokeOrDefault(() => new ItsPlayersTurnToChallengeNotification 
            { 
                PlayerId = PlayerWhoseTurnToChallenge.Value,
                LastPlayerId = LastPlayerId,
                ClaimedRank = LastClaimedRank
            });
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
            player.ChosenCard = card;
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
                player.ChosenCard = null;
                player.Score = 0;
                player.HasChallengedClaim = false;
                player.Hand.Clear();

                for (int i = 0; i < HandSize; i++)
                {
                    if (StockPile.Count > 0)
                    {
                        var card = StockPile.Pop();
                        player.Hand.Add(card);
                    }
                }
            }

            CurrentPlayerIndex = new Random(Seed).Next(0, Players.Count);
        }
        protected override GameState GetState()
        {
            if (Players.Any(p => p.Score >= WinningScore))
            {
                return GameState.Finished;
            }
            
            var stillPlayingPlayers = Players.Where(p => p.IsStillPlaying()).ToList();
            if (stillPlayingPlayers.Count <= 1)
            {
                return GameState.Finished;
            }
            
            return GameState.Running;
        }

        private async Task MoveToNextPlayerAsync()
        {
            if (State == GameState.Finished)
            {
                var winner = Players.FirstOrDefault(p => p.Score >= WinningScore);
                if (winner != null)
                {
                    await GameEnded.InvokeOrDefault(() => new GameEndedNotification
                    {
                        Players = Players.Select(p => new PlayerData
                        {
                            Id = p.Id,
                            Name = p.Name,
                            CardsInHand = p.Hand.Count
                        }).ToList(),
                        WinnerId = winner.Id,
                        WinnerName = winner.Name
                    });
                    return;
                }
                else
                {
                    var lastPlayerStanding = Players.FirstOrDefault(p => p.IsStillPlaying());
                    if (lastPlayerStanding != null)
                    {
                        await GameEnded.InvokeOrDefault(() => new GameEndedNotification
                        {
                            Players = Players.Select(p => new PlayerData
                            {
                                Id = p.Id,
                                Name = p.Name,
                                CardsInHand = p.Hand.Count
                            }).ToList(),
                            WinnerId = lastPlayerStanding.Id,
                            WinnerName = lastPlayerStanding.Name
                        });
                        return;
                    }
                }
            }

            do
            {
                CurrentPlayerIndex = (CurrentPlayerIndex + 1) % Players.Count;
            } 
            while (!Players[CurrentPlayerIndex].IsStillPlaying() && Players.Any(p => p.IsStillPlaying()));
            
            var current = CurrentPlayer;
            await ItsYourTurn.InvokeOrDefault(current.Id, () => new ItsYourTurnNotification
            {
                PlayerViewOfGame = GetPlayerView(current)
            });
            await ItsPlayersTurn.InvokeOrDefault(() => new ItsPlayersTurnNotification { PlayerId = current.Id });
        }

        private PlayerViewOfGame GetPlayerView(TruthOrTrumpPlayer player)
        {
            return new PlayerViewOfGame
            {
                Hand = player.Hand,
                CurrentCard = player.ChosenCard,
                Score = player.Score,
                OtherPlayers = Players.Where(p => p.Id != player.Id).Select(ToOtherPlayer).ToList(),
                HasAnyChallengedClaim = Players.Any(p => p.HasChallengedClaim && p.Id != player.Id),
                WaitingForChallenges = WaitingForChallenges,
                LastClaimedRank = LastClaimedRank,
                DiscardPileCount = DiscardPile.Count,
                StockPileCount = StockPile.Count,
                IsYourTurnToChallenge = PlayerWhoseTurnToChallenge == player.Id,
                LastPlayerId = LastPlayerId
            };
        }

        private static OtherTruthOrTrumpPlayer ToOtherPlayer(TruthOrTrumpPlayer p)
        {
            return new OtherTruthOrTrumpPlayer
            {
                PlayerId = p.Id,
                PlayerName = p.Name,
                Score = p.Score,
                HasChallengedClaim = p.HasChallengedClaim,
                IsEliminated = !p.IsStillPlaying()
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

        private async Task CheckForEliminations()
        {
            var eliminatedPlayers = Players.Where(p => p.Score <= LosingScore && p.IsStillPlaying()).ToList();
            
            foreach (var player in eliminatedPlayers)
            {
                await PlayerEliminated.InvokeOrDefault(new PlayerEliminatedNotification
                {
                    PlayerId = player.Id,
                    PlayerName = player.Name,
                    FinalScore = player.Score
                });
            }
        }
    }
}
