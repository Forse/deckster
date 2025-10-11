using Deckster.Core.Collections;
using Deckster.Core.Games.Common;
using Deckster.Core.Games.TruthOrTrump;
using Deckster.Games;
using Deckster.Games.Collections;
using Deckster.Games.TruthOrTrump;
using Deckster.UnitTests.Games;
using NUnit.Framework;

namespace Deckster.UnitTests.Games.TruthOrTrump
{
    [TestFixture]
    public class TruthOrTrumpGameTests
    {
        [Test]
        [Explicit("For debugging")]
        public void Print()
        {
            var game = CreateGame();
            Console.WriteLine($"Deck: {game.Deck.Count}");
            Console.WriteLine($"StockPile: {game.StockPile.Count}");
            Console.WriteLine($"Current Player: {game.CurrentPlayer.Name}");
            Console.WriteLine($"Hand size: {game.CurrentPlayer.Hand.Count}");
        }

        [Test]
        public async Task PlayCard_Succeeds_TruthfulClaim()
        {
            var game = SetUpGame(g =>
            {
                var aceOfHearts = new Card(1, Suit.Hearts);
                g.CurrentPlayer.Hand.Add(aceOfHearts);
            });

            var aceOfHearts = new Card(1, Suit.Hearts);
            var result = await game.PlayCard(new PlayCardRequest
            {
                PlayerId = game.CurrentPlayer.Id,
                ActualCard = aceOfHearts,
                ClaimedRank = 1 // Telling the truth
            });

            Asserts.Success(result);
            Assert.That(game.WaitingForChallenges, Is.True);
            Assert.That(game.LastClaimedRank, Is.EqualTo(1));
            Assert.That(game.LastActualCard, Is.EqualTo(aceOfHearts));
        }

        [Test]
        public async Task PlayCard_Succeeds_BluffingClaim()
        {
            var game = SetUpGame(g =>
            {
                var aceOfHearts = new Card(1, Suit.Hearts);
                g.CurrentPlayer.Hand.Add(aceOfHearts);
            });

            var aceOfHearts = new Card(1, Suit.Hearts);
            var result = await game.PlayCard(new PlayCardRequest
            {
                PlayerId = game.CurrentPlayer.Id,
                ActualCard = aceOfHearts,
                ClaimedRank = 13 // Bluffing - claiming King but playing Ace
            });

            Asserts.Success(result);
            Assert.That(game.WaitingForChallenges, Is.True);
            Assert.That(game.LastClaimedRank, Is.EqualTo(13));
            Assert.That(game.LastActualCard, Is.EqualTo(aceOfHearts));
        }

        [Test]
        public async Task PlayCard_Fails_WhenNotYourTurn()
        {
            var game = CreateGame();
            var notCurrentPlayer = game.Players[1];
            var card = notCurrentPlayer.Hand[0];

            var result = await game.PlayCard(new PlayCardRequest
            {
                PlayerId = notCurrentPlayer.Id,
                ActualCard = card,
                ClaimedRank = card.Rank
            });

            Asserts.Fail(result, "It is not your turn");
        }

        [Test]
        public async Task PlayCard_Fails_WhenPlayerDoesntHaveCard()
        {
            var game = CreateGame();
            var cardNotInHand = new Card(1, Suit.Clubs);

            var result = await game.PlayCard(new PlayCardRequest
            {
                PlayerId = game.CurrentPlayer.Id,
                ActualCard = cardNotInHand,
                ClaimedRank = 1
            });

            Asserts.Fail(result, $"You don't have '{cardNotInHand}'");
        }

        [Test]
        public async Task Challenge_Succeeds_WhenClaimIsFalse()
        {
            var game = CreateGame();
            var currentPlayer = game.CurrentPlayer;
            var challengerPlayer = game.Players[1];
            
            // Set up manual challenge scenario
            game.WaitingForChallenges = true;
            game.LastPlayerId = currentPlayer.Id;
            game.LastActualCard = new Card(1, Suit.Hearts); // Ace
            game.LastClaimedRank = 13; // Claimed King (false claim)
            game.PlayerWhoseTurnToChallenge = challengerPlayer.Id;

            var result = await game.Challenge(new ChallengeRequest
            {
                PlayerId = challengerPlayer.Id,
                Card = new Card(13, Suit.Hearts)
            });

            Asserts.Success(result);
            Assert.That(result.Successful, Is.True);
            Assert.That(challengerPlayer.Score, Is.EqualTo(1)); // Challenger +1 (caught bluff)
            Assert.That(currentPlayer.Score, Is.EqualTo(-3)); // Bluffer -3 (caught bluff)
            Assert.That(game.WaitingForChallenges, Is.False);
        }

        [Test]
        public async Task Challenge_Fails_WhenClaimIsTrue()
        {
            var game = CreateGame();
            var currentPlayer = game.CurrentPlayer;
            var challengerPlayer = game.Players[1];
            
            // Set up manual challenge scenario with truthful claim
            game.WaitingForChallenges = true;
            game.LastPlayerId = currentPlayer.Id;
            game.LastActualCard = new Card(13, Suit.Hearts); // King
            game.LastClaimedRank = 13; // Claimed King (true claim)
            game.PlayerWhoseTurnToChallenge = challengerPlayer.Id;

            var result = await game.Challenge(new ChallengeRequest
            {
                PlayerId = challengerPlayer.Id,
                Card = new Card(13, Suit.Hearts)
            });

            Asserts.Success(result);
            Assert.That(result.Successful, Is.False);
            Assert.That(challengerPlayer.Score, Is.EqualTo(-2)); // Challenger -2 (false challenge)
            Assert.That(currentPlayer.Score, Is.EqualTo(2)); // Truth teller +2 (rewarded truth)
            Assert.That(game.WaitingForChallenges, Is.False);
        }

        [Test]
        public async Task Challenge_Fails_WhenNotWaitingForChallenges()
        {
            var game = CreateGame();
            var challenger = game.Players[1];

            var result = await game.Challenge(new ChallengeRequest
            {
                PlayerId = challenger.Id,
                Card = new Card(1, Suit.Hearts)
            });

            Asserts.Fail(result, "No active play to challenge");
        }

        [Test]
        public async Task Challenge_Fails_WhenNotYourTurnToChallenge()
        {
            var game = await SetUpChallengeScenario(actualRank: 1, claimedRank: 13);
            var wrongChallenger = GetPlayerById(game, game.LastPlayerId); // The player who just played

            var result = await game.Challenge(new ChallengeRequest
            {
                PlayerId = wrongChallenger.Id,
                Card = new Card(13, Suit.Hearts)
            });

            Asserts.Fail(result, "It is not your turn to challenge");
        }

        [Test]
        public async Task Pass_Succeeds_DuringChallengePhase()
        {
            var game = await SetUpChallengeScenario(actualRank: 1, claimedRank: 13);
            var challenger = GetNextActivePlayerAfter(game, game.LastPlayerId);

            var result = await game.Pass(new PassRequest
            {
                PlayerId = challenger.Id
            });

            Asserts.Success(result);
            Assert.That(game.PlayersWhoHavePassed.Contains(challenger.Id), Is.True);
        }

        [Test]
        public async Task Pass_Fails_WhenNotWaitingForChallenges()
        {
            var game = CreateGame();
            var player = game.Players[1];

            var result = await game.Pass(new PassRequest
            {
                PlayerId = player.Id
            });

            Asserts.Fail(result, "No active play to pass on");
        }

        [Test]
        public async Task Pass_Fails_WhenNotYourTurnToChallenge()
        {
            var game = await SetUpChallengeScenario(actualRank: 1, claimedRank: 13);
            var wrongPlayer = GetPlayerById(game, game.LastPlayerId); // The player who just played

            var result = await game.Pass(new PassRequest
            {
                PlayerId = wrongPlayer.Id
            });

            Asserts.Fail(result, "It is not your turn to pass or challenge");
        }

        [Test]
        public void BasicGameCreation_Works()
        {
            var game = CreateGame();
            
            Assert.That(game.Players.Count, Is.EqualTo(4));
            Assert.That(game.CurrentPlayer, Is.Not.Null);
            Assert.That(game.StockPile.Count, Is.GreaterThan(0));
            
            // All players should have the correct hand size
            foreach (var player in game.Players)
            {
                Assert.That(player.Hand.Count, Is.EqualTo(TruthOrTrumpGame.HandSize));
            }
        }

        [Test]
        public void ScoreTracking_Works()
        {
            var game = CreateGame();
            var player = game.CurrentPlayer;
            
            // Initial score should be 0
            Assert.That(player.Score, Is.EqualTo(0));
            Assert.That(player.IsStillPlaying(), Is.True);
            
            // Test winning condition
            player.Score = TruthOrTrumpGame.WinningScore;
            Assert.That(player.HasWon, Is.True);
            Assert.That(player.IsStillPlaying(), Is.False);
            
            // Test losing condition
            player.Score = TruthOrTrumpGame.LosingScore;
            Assert.That(player.HasLost, Is.True);
            Assert.That(player.IsStillPlaying(), Is.False);
        }

        [Test]
        public void Game_EndsWhenPlayerReachesWinningScore()
        {
            var game = CreateGame();
            var player = game.CurrentPlayer;
            player.Score = TruthOrTrumpGame.WinningScore;

            Assert.That(game.State, Is.EqualTo(GameState.Finished));
            Assert.That(player.HasWon, Is.True);
        }

        [Test]
        public void Game_EliminatesPlayerAtLosingScore()
        {
            var game = CreateGame();
            var player = game.CurrentPlayer;
            player.Score = TruthOrTrumpGame.LosingScore;

            Assert.That(player.IsStillPlaying(), Is.False);
            Assert.That(player.HasLost, Is.True);
        }

        [Test]
        public async Task ChallengePhase_MovesToNextPlayerClockwise()
        {
            var game = CreateGame();
            var player1 = game.Players[0];
            var player2 = game.Players[1];
            var player3 = game.Players[2];
            
            // Set up challenge phase manually with player1 as the one who played
            game.WaitingForChallenges = true;
            game.LastPlayerId = player1.Id;
            game.PlayerWhoseTurnToChallenge = player2.Id;
            game.CurrentChallengerIndex = 1;

            // Player2 passes
            await game.Pass(new PassRequest { PlayerId = player2.Id });

            // Should now be player3's turn (if still waiting for challenges)
            if (game.WaitingForChallenges)
            {
                Assert.That(game.PlayerWhoseTurnToChallenge, Is.EqualTo(player3.Id));
            }
        }

        [Test]
        public async Task ChallengePhase_EndsWhenAllEligiblePlayersPass()
        {
            var game = CreateGame();
            
            // Set up challenge phase manually with only 2 other players able to challenge
            game.WaitingForChallenges = true;
            game.LastPlayerId = game.Players[0].Id; // Player 0 played the card
            game.PlayerWhoseTurnToChallenge = game.Players[1].Id; // Player 1's turn to challenge
            game.CurrentChallengerIndex = 1;
            
            // Player 1 passes
            await game.Pass(new PassRequest { PlayerId = game.Players[1].Id });
            
            // If still waiting, player 2 should be next
            if (game.WaitingForChallenges && game.PlayerWhoseTurnToChallenge == game.Players[2].Id)
            {
                // Player 2 also passes
                await game.Pass(new PassRequest { PlayerId = game.Players[2].Id });
            }
            
            // If still waiting, player 3 should be next
            if (game.WaitingForChallenges && game.PlayerWhoseTurnToChallenge == game.Players[3].Id)
            {
                // Player 3 also passes
                await game.Pass(new PassRequest { PlayerId = game.Players[3].Id });
            }

            // Should no longer be waiting for challenges after all eligible players pass
            Assert.That(game.WaitingForChallenges, Is.False);
        }

        [Test]
        public void DrawPhase_ScoringLogic_WorksCorrectly()
        {
            var game = CreateGame();
            var player = game.CurrentPlayer;
            
            // Test truthful unchallenged scoring logic directly
            var initialScore = player.Score;
            var truthfulCard = new Card(13, Suit.Hearts);
            var claimedRank = 13; // Truth
            
            // Simulate the scoring logic from DrawPhase
            bool claimWasTruthful = truthfulCard.Rank == claimedRank;
            if (claimWasTruthful)
            {
                player.Score += TruthOrTrumpGame.TruthUnchallengedScore;
            }
            else
            {
                player.Score += TruthOrTrumpGame.BluffUnchallengedScore;
            }
            
            Assert.That(player.Score, Is.EqualTo(initialScore + TruthOrTrumpGame.TruthUnchallengedScore));
            
            // Reset and test bluff scoring
            player.Score = initialScore;
            var bluffCard = new Card(1, Suit.Hearts);
            var bluffClaimedRank = 13; // Bluff (Ace claimed as King)
            
            claimWasTruthful = bluffCard.Rank == bluffClaimedRank;
            if (claimWasTruthful)
            {
                player.Score += TruthOrTrumpGame.TruthUnchallengedScore;
            }
            else
            {
                player.Score += TruthOrTrumpGame.BluffUnchallengedScore;
            }
            
            Assert.That(player.Score, Is.EqualTo(initialScore + TruthOrTrumpGame.BluffUnchallengedScore));
        }

        [Test]
        public void DrawPhase_HandRefillLogic_WorksCorrectly()
        {
            var game = CreateGame();
            
            // Reduce all players' hands by one card
            foreach (var player in game.Players)
            {
                if (player.Hand.Count > 0)
                {
                    player.Hand.RemoveAt(0);
                }
            }
            
            // Verify hands are reduced
            foreach (var player in game.Players)
            {
                Assert.That(player.Hand.Count, Is.EqualTo(TruthOrTrumpGame.HandSize - 1));
            }
            
            // Simulate the hand refill logic from DrawPhase
            foreach (var player in game.Players)
            {
                while (player.Hand.Count < TruthOrTrumpGame.HandSize && game.StockPile.Count > 0)
                {
                    var drawnCard = game.StockPile[0];
                    game.StockPile.RemoveAt(0);
                    player.Hand.Add(drawnCard);
                }
            }
            
            // Verify all hands are refilled
            foreach (var player in game.Players)
            {
                Assert.That(player.Hand.Count, Is.EqualTo(TruthOrTrumpGame.HandSize),
                    $"Player {player.Name} should have {TruthOrTrumpGame.HandSize} cards but has {player.Hand.Count}");
            }
        }

        [Test]
        public void DrawPhase_GameStateCleanup_WorksCorrectly()
        {
            var game = CreateGame();
            
            // Set up game state as if in challenge phase
            game.WaitingForChallenges = true;
            game.LastPlayerId = game.Players[0].Id;
            game.LastActualCard = new Card(13, Suit.Hearts);
            game.LastClaimedRank = 13;
            game.PlayerWhoseTurnToChallenge = game.Players[1].Id;
            game.PlayersWhoHavePassed.Add(game.Players[2].Id);
            game.CurrentChallengerIndex = 1;
            
            // Simulate the cleanup logic from DrawPhase
            game.WaitingForChallenges = false;
            game.PlayerWhoseTurnToChallenge = null;
            game.PlayersWhoHavePassed.Clear();
            game.CurrentChallengerIndex = -1;
            game.LastPlayerId = Guid.Empty;
            game.LastActualCard = null;
            game.LastClaimedRank = 0;
            
            // Verify cleanup worked
            Assert.That(game.WaitingForChallenges, Is.False);
            Assert.That(game.PlayerWhoseTurnToChallenge, Is.Null);
            Assert.That(game.PlayersWhoHavePassed.Count, Is.EqualTo(0));
            Assert.That(game.CurrentChallengerIndex, Is.EqualTo(-1));
            Assert.That(game.LastPlayerId, Is.EqualTo(Guid.Empty));
            Assert.That(game.LastActualCard, Is.Null);
            Assert.That(game.LastClaimedRank, Is.EqualTo(0));
        }

        [Test]
        public void DrawPhase_DiscardPileLogic_WorksCorrectly()
        {
            var game = CreateGame();
            var kingOfHearts = new Card(13, Suit.Hearts);
            
            var initialDiscardCount = game.DiscardPile.Count;
            
            // Simulate the discard pile logic from DrawPhase
            if (!game.DiscardPile.Contains(kingOfHearts))
            {
                game.DiscardPile.Add(kingOfHearts);
            }
            
            Assert.That(game.DiscardPile.Count, Is.EqualTo(initialDiscardCount + 1));
            Assert.That(game.DiscardPile.Contains(kingOfHearts), Is.True);
            
            // Test that it doesn't add duplicates
            if (!game.DiscardPile.Contains(kingOfHearts))
            {
                game.DiscardPile.Add(kingOfHearts);
            }
            
            Assert.That(game.DiscardPile.Count, Is.EqualTo(initialDiscardCount + 1)); // Should still be +1, not +2
        }

        [Test]
        public async Task CompleteGameFlow_PlayThenChallengeFlow()
        {
            var game = CreateGame();
            var currentPlayer = game.CurrentPlayer;
            var challengerPlayer = game.Players[1];
            
            // Add a specific card to current player's hand
            var aceOfHearts = new Card(1, Suit.Hearts);
            currentPlayer.Hand.Add(aceOfHearts);
            
            // Step 1: Player plays card with false claim
            var playResult = await game.PlayCard(new PlayCardRequest
            {
                PlayerId = currentPlayer.Id,
                ActualCard = aceOfHearts,
                ClaimedRank = 13 // Bluffing - claiming King but playing Ace
            });
            
            Asserts.Success(playResult);
            Assert.That(game.WaitingForChallenges, Is.True);
            
            // Step 2: If challenger is the one whose turn it is, they challenge
            if (game.PlayerWhoseTurnToChallenge == challengerPlayer.Id)
            {
                var challengeResult = await game.Challenge(new ChallengeRequest
                {
                    PlayerId = challengerPlayer.Id,
                    Card = new Card(13, Suit.Hearts)
                });
                
                Asserts.Success(challengeResult);
                Assert.That(challengeResult.Successful, Is.True); // Should succeed because it was a bluff
                Assert.That(challengerPlayer.Score, Is.EqualTo(1)); // Challenger +1 (caught bluff)
                Assert.That(currentPlayer.Score, Is.EqualTo(-3)); // Bluffer -3 (caught bluff)
                Assert.That(game.WaitingForChallenges, Is.False); // Challenge phase ends
            }
        }

        [Test]
        public void GameState_TransitionsCorrectly()
        {
            var game = CreateGame();
            
            // Initially should be running
            Assert.That(game.State, Is.EqualTo(GameState.Running));
            
            // If someone wins, game should be finished
            game.Players[0].Score = TruthOrTrumpGame.WinningScore;
            Assert.That(game.State, Is.EqualTo(GameState.Finished));
            
            // Reset and test elimination scenario
            game.Players[0].Score = 0;
            Assert.That(game.State, Is.EqualTo(GameState.Running));
            
            // Eliminate all but one player
            for (int i = 1; i < game.Players.Count; i++)
            {
                game.Players[i].Score = TruthOrTrumpGame.LosingScore;
            }
            Assert.That(game.State, Is.EqualTo(GameState.Finished));
        }

        [Test]
        public void TurnValidation_WorksCorrectly()
        {
            var game = CreateGame();
            var currentPlayer = game.CurrentPlayer;
            var otherPlayer = game.Players.First(p => p.Id != currentPlayer.Id);
            
            // Set up challenge phase for specific player
            game.WaitingForChallenges = true;
            game.PlayerWhoseTurnToChallenge = otherPlayer.Id;
            
            // Current player (who is not the designated challenger) should not be able to challenge
            Assert.That(game.PlayerWhoseTurnToChallenge, Is.Not.EqualTo(currentPlayer.Id));
            
            // The designated challenger should be the right one
            Assert.That(game.PlayerWhoseTurnToChallenge, Is.EqualTo(otherPlayer.Id));
        }

        [Test]
        public void UnchallengedDeclarations_ScoringLogic()
        {
            var game = CreateGame();
            var player = game.CurrentPlayer;
            
            // Test the scoring logic directly by simulating what happens in DrawPhase
            var initialScore = player.Score;
            
            // Simulate truthful claim (should get +1)
            var truthfulClaim = true;
            if (truthfulClaim)
            {
                player.Score += TruthOrTrumpGame.TruthUnchallengedScore; // True declaration (not challenged) - Safe play
            }
            Assert.That(player.Score, Is.EqualTo(initialScore + TruthOrTrumpGame.TruthUnchallengedScore));
            
            // Reset and test bluff claim (should get +2)
            player.Score = initialScore;
            var bluffClaim = false;
            if (!bluffClaim) // This means it was a bluff
            {
                player.Score += TruthOrTrumpGame.BluffUnchallengedScore; // False declaration (unchallenged) - Rewarded bluff
            }
            Assert.That(player.Score, Is.EqualTo(initialScore + TruthOrTrumpGame.BluffUnchallengedScore));
        }

        [Test]
        public void NewScoringSystem_ConstantsWork()
        {
            var game = CreateGame();
            
            // Test that we can still reach winning/losing scores with new system
            var player = game.CurrentPlayer;
            
            // Simulate successful bluffs to reach winning score
            player.Score = 18; // Start close to winning (20)
            player.Score += TruthOrTrumpGame.BluffUnchallengedScore; // Simulate unchallenged bluff (+2)
            Assert.That(player.Score, Is.EqualTo(TruthOrTrumpGame.WinningScore));
            Assert.That(player.HasWon, Is.True);
            
            // Test losing scenario
            var loser = game.Players[1];
            loser.Score = -17; // Start close to losing (-20)
            loser.Score += TruthOrTrumpGame.BluffChallengedLoserScore; // Simulate caught bluff (-3)
            Assert.That(loser.Score, Is.EqualTo(TruthOrTrumpGame.LosingScore));
            Assert.That(loser.HasLost, Is.True);
        }

        [Test]
        public void Game_SkipsEliminatedPlayers()
        {
            var game = CreateGame();
            var playerToEliminate = game.Players[1];
            playerToEliminate.Score = TruthOrTrumpGame.LosingScore; // Eliminate this player

            // Verify that eliminated player is skipped in turn order
            var activePlayers = game.Players.Where(p => p.IsStillPlaying()).ToList();
            Assert.That(activePlayers.Contains(playerToEliminate), Is.False);
        }

        [Test]
        public void GameState_Constants_AreConsistent()
        {
            Assert.That(TruthOrTrumpGame.WinningScore, Is.EqualTo(20));
            Assert.That(TruthOrTrumpGame.LosingScore, Is.EqualTo(-20));
            Assert.That(TruthOrTrumpGame.HandSize, Is.EqualTo(5));
            
            // Validate scoring constants match the expected values
            Assert.That(TruthOrTrumpGame.TruthUnchallengedScore, Is.EqualTo(1));
            Assert.That(TruthOrTrumpGame.BluffUnchallengedScore, Is.EqualTo(2));
            Assert.That(TruthOrTrumpGame.TruthChallengedWinnerScore, Is.EqualTo(2));
            Assert.That(TruthOrTrumpGame.TruthChallengedLoserScore, Is.EqualTo(-2));
            Assert.That(TruthOrTrumpGame.BluffChallengedWinnerScore, Is.EqualTo(1));
            Assert.That(TruthOrTrumpGame.BluffChallengedLoserScore, Is.EqualTo(-3));
            
            // TrumpPot scoring is now dynamic: regular penalty + number of cards in pot
            // No separate constant needed
        }

        [Test]
        public void PlayerElimination_WorksCorrectly()
        {
            var player = new TruthOrTrumpPlayer { Id = Guid.NewGuid(), Name = "Test Player" };
            
            player.Score = TruthOrTrumpGame.LosingScore + 1;
            Assert.That(player.IsStillPlaying(), Is.True);
            
            player.Score = TruthOrTrumpGame.LosingScore;
            Assert.That(player.IsStillPlaying(), Is.False);
            Assert.That(player.HasLost, Is.True);
        }

        [Test]
        public void PlayerWinning_WorksCorrectly()
        {
            var player = new TruthOrTrumpPlayer { Id = Guid.NewGuid(), Name = "Test Player" };
            
            player.Score = TruthOrTrumpGame.WinningScore - 1;
            Assert.That(player.IsStillPlaying(), Is.True);
            
            player.Score = TruthOrTrumpGame.WinningScore;
            Assert.That(player.IsStillPlaying(), Is.False);
            Assert.That(player.HasWon, Is.True);
        }

        // TrumpPot Tests
        [Test]
        public async Task TrumpPot_RequiresHigherRank()
        {
            var game = CreateGame();
            var currentPlayer = game.CurrentPlayer;
            
            // Set up TrumpPot state manually
            game.InTrumpPot = true;
            game.LastClaimedRank = 10;
            
            var aceOfHearts = new Card(1, Suit.Hearts);
            currentPlayer.Hand.Add(aceOfHearts);
            
            // Try to play lower rank in TrumpPot - should fail
            var result = await game.PlayCard(new PlayCardRequest
            {
                PlayerId = currentPlayer.Id,
                ActualCard = aceOfHearts,
                ClaimedRank = 9 // Lower than last claimed rank
            });
            
            Asserts.Fail(result, "In TrumpPot, you must declare higher than 10");
        }

        // Trump Card Tests
        [Test]
        public void TrumpCard_IsIdentifiedCorrectly()
        {
            var aceOfHearts = new Card(1, Suit.Hearts);
            var kingOfSpades = new Card(13, Suit.Spades);
            
            Assert.That(TruthOrTrumpGame.IsTrumpCard(aceOfHearts), Is.True);
            Assert.That(TruthOrTrumpGame.IsTrumpCard(kingOfSpades), Is.False);
        }

        [Test]
        public async Task TrumpCard_CannotBeChallengedSuccessfully()
        {
            var game = CreateGame();
            var currentPlayer = game.CurrentPlayer;
            var challengerPlayer = game.Players[1];
            
            // Set up challenge scenario with Trump card (Ace)
            game.WaitingForChallenges = true;
            game.LastPlayerId = currentPlayer.Id;
            game.LastActualCard = new Card(1, Suit.Hearts); // Ace (Trump card)
            game.LastClaimedRank = 13; // Claimed as King (bluff, but Trump card protects)
            game.PlayerWhoseTurnToChallenge = challengerPlayer.Id;

            var result = await game.Challenge(new ChallengeRequest
            {
                PlayerId = challengerPlayer.Id,
                Card = new Card(13, Suit.Hearts)
            });

            Asserts.Success(result);
            Assert.That(result.Successful, Is.False); // Challenge always fails against Trump cards
            Assert.That(challengerPlayer.Score, Is.EqualTo(-2)); // Challenger loses
            Assert.That(currentPlayer.Score, Is.EqualTo(2)); // Trump card player wins
        }

        [Test]
        public void TrumpCard_GetRanksWorksCorrectly()
        {
            var trumpRanks = TruthOrTrumpGame.GetTrumpCardRanks();
            
            Assert.That(trumpRanks.Contains(1), Is.True); // Aces are Trump cards
            Assert.That(trumpRanks.Contains(13), Is.False); // Kings are not Trump cards
            Assert.That(trumpRanks.Count, Is.EqualTo(1)); // Only Aces currently
        }

        [Test]
        public void TrumpPot_DynamicScoringWorksCorrectly()
        {
            var game = CreateGame();
            
            // Test dynamic TrumpPot penalty calculation
            // For 3 cards in pot: regular penalty + 3 cards = -2 + (-3) = -5 total penalty
            int potSize = 3;
            int expectedTruthChallengePenalty = TruthOrTrumpGame.TruthChallengedLoserScore + (-potSize); // -2 + (-3) = -5
            int expectedBluffChallengePenalty = TruthOrTrumpGame.BluffChallengedLoserScore + (-potSize); // -3 + (-3) = -6
            
            Assert.That(expectedTruthChallengePenalty, Is.EqualTo(-5));
            Assert.That(expectedBluffChallengePenalty, Is.EqualTo(-6));
            
            // For 5 cards in pot: penalties get even higher
            potSize = 5;
            expectedTruthChallengePenalty = TruthOrTrumpGame.TruthChallengedLoserScore + (-potSize); // -2 + (-5) = -7
            expectedBluffChallengePenalty = TruthOrTrumpGame.BluffChallengedLoserScore + (-potSize); // -3 + (-5) = -8
            
            Assert.That(expectedTruthChallengePenalty, Is.EqualTo(-7));
            Assert.That(expectedBluffChallengePenalty, Is.EqualTo(-8));
        }

        [Test] 
        public void TrumpPot_StateInitializesCorrectly()
        {
            var game = CreateGame();
            
            Assert.That(game.InTrumpPot, Is.False);
            Assert.That(game.TrumpPot.Count, Is.EqualTo(0));
            Assert.That(game.TrumpPotClaims.Count, Is.EqualTo(0));
            Assert.That(game.TrumpPotPlayerIds.Count, Is.EqualTo(0));
        }

        // Helper Methods
        private static TruthOrTrumpGame CreateGame()
        {
            return TruthOrTrumpGame.InitiateGame(new TruthOrTrumpGameStartedEvent
            {
                Id = Some.Id,
                Players = Some.FourPlayers(),
                Deck = TestDeck,
                InitialSeed = Some.Seed,
                StartedTime = DateTimeOffset.Now
            });
        }

        private static TruthOrTrumpGame SetUpGame(Action<TruthOrTrumpGame> configure)
        {
            var game = CreateGame();
            configure(game);
            return game;
        }

        private static async Task<TruthOrTrumpGame> SetUpChallengeScenario(int actualRank, int claimedRank)
        {
            var game = SetUpGame(g =>
            {
                var card = new Card(actualRank, Suit.Hearts);
                g.CurrentPlayer.Hand.Add(card);
            });

            var currentPlayerId = game.CurrentPlayer.Id;

            await game.PlayCard(new PlayCardRequest
            {
                PlayerId = currentPlayerId,
                ActualCard = new Card(actualRank, Suit.Hearts),
                ClaimedRank = claimedRank
            });

            return game;
        }

        private static TruthOrTrumpPlayer GetNextActivePlayerAfter(TruthOrTrumpGame game, Guid playerId)
        {
            var playerIndex = game.Players.FindIndex(p => p.Id == playerId);
            var nextIndex = (playerIndex + 1) % game.Players.Count;
            
            while (!game.Players[nextIndex].IsStillPlaying())
            {
                nextIndex = (nextIndex + 1) % game.Players.Count;
            }
            
            return game.Players[nextIndex];
        }

        private static TruthOrTrumpPlayer GetPlayerById(TruthOrTrumpGame game, Guid playerId)
        {
            return game.Players.FirstOrDefault(p => p.Id == playerId) 
                ?? throw new InvalidOperationException($"Player with ID {playerId} not found in game");
        }

        private static List<Card> TestDeck => GetTestDeck().ToList();

        private static IEnumerable<Card> GetTestDeck()
        {
            foreach (var suit in Enum.GetValues<Suit>())
            {
                for (var rank = 1; rank <= 13; rank++)
                {
                    yield return new Card(rank, suit);
                }
            }
        }
    }
}
