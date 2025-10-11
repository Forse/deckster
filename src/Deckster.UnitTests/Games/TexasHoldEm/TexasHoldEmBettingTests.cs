using NUnit.Framework;
using Deckster.Games;
using Deckster.Games.TexasHoldEm;
using Deckster.Core.Games.Common;
using Deckster.Core.Games.TexasHoldEm;

namespace Deckster.UnitTests.Games.TexasHoldEm
{
    [TestFixture]
    public class TexasHoldEmBettingTests
    {
        private TexasHoldEmGame _game;
        private List<Guid> _playerIds;

        [SetUp]
        public void SetUp()
        {
            // Create a standard game with 4 players
            _playerIds = new List<Guid>
            {
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid()
            };

            var players = _playerIds.Select((id, index) => new PlayerData
            {
                Id = id,
                Name = $"Player{index + 1}"
            }).ToList();

            var deck = CreateDeck();

            var createdEvent = new TexasHoldEmCreatedEvent
            {
                Id = Guid.NewGuid(),
                Name = "Test Game",
                StartedTime = DateTimeOffset.Now,
                InitialSeed = 12345,
                Deck = deck,
                Players = players,
                StackSize = 1000,
                BigBlindSize = 10,
                NumberOfRounds = 100
            };

            _game = TexasHoldEmGame.Instantiate(createdEvent);
        }

        private List<Card> CreateDeck()
        {
            var deck = new List<Card>();
            foreach (Suit suit in Enum.GetValues(typeof(Suit)))
            {
                for (int rank = 1; rank <= 13; rank++)
                {
                    deck.Add(new Card { Suit = suit, Rank = rank });
                }
            }
            return deck;
        }

        [Test]
        public async Task TestPreFlopBettingRound_SimpleFoldSequence()
        {
            // Start the game
            await _game.StartAsync();

            // Player 3 (first to act after blinds) folds
            var response = await _game.PlayerFoldRequest(new FoldRequest { PlayerId = _playerIds[2] });
            Assert.That(response.Error, Is.Null);

            // Player 4 folds
            response = await _game.PlayerFoldRequest(new FoldRequest { PlayerId = _playerIds[3] });
            Assert.That(response.Error, Is.Null);

            // Player 1 (small blind) folds
            response = await _game.PlayerFoldRequest(new FoldRequest { PlayerId = _playerIds[0] });
            Assert.That(response.Error, Is.Null);

            // Player 2 (big blind) wins by default
            Assert.That(_game.State, Is.EqualTo(GameState.RoundFinished));
        }

        [Test]
        public async Task TestPreFlopBettingRound_CallAndCheck()
        {
            await _game.StartAsync();

            // Player 3 calls big blind (10)
            var callResponse = await _game.PlayerCallRequest(new CallRequest { PlayerId = _playerIds[2] });
            Assert.That(callResponse.Error, Is.Null);

            // Player 4 calls
            callResponse = await _game.PlayerCallRequest(new CallRequest { PlayerId = _playerIds[3] });
            Assert.That(callResponse.Error, Is.Null);

            // Player 1 (small blind) calls - needs to add 5 more
            callResponse = await _game.PlayerCallRequest(new CallRequest { PlayerId = _playerIds[0] });
            Assert.That(callResponse.Error, Is.Null);

            // Player 2 (big blind) gets option to raise or check
            // Big blind checks (doesn't raise)
            var checkResponse = await _game.PlayerCheckRequest(new CheckRequest { PlayerId = _playerIds[1] });
            Assert.That(checkResponse.Error, Is.Null);

            // Verify we've moved to the flop
            Assert.That(_game.CardsInPlay.Count, Is.EqualTo(3), "Should have revealed the flop");
        }

        [Test]
        public async Task TestPreFlopBettingRound_RaiseAndReraise()
        {
            await _game.StartAsync();

            // Player 3 raises to 30
            var betResponse = await _game.PlayerBetRequest(new BetRequest { PlayerId = _playerIds[2], Bet = 30 });
            Assert.That(betResponse.Error, Is.Null);

            // Player 4 re-raises to 60
            betResponse = await _game.PlayerBetRequest(new BetRequest { PlayerId = _playerIds[3], Bet = 60 });
            Assert.That(betResponse.Error, Is.Null);

            // Player 1 folds
            var foldResponse = await _game.PlayerFoldRequest(new FoldRequest { PlayerId = _playerIds[0] });
            Assert.That(foldResponse.Error, Is.Null);

            // Player 2 (big blind) calls 50 more
            betResponse = await _game.PlayerBetRequest(new BetRequest { PlayerId = _playerIds[1], Bet = 50 });
            Assert.That(betResponse.Error, Is.Null);

            // Player 3 needs to call 30 more
            betResponse = await _game.PlayerBetRequest(new BetRequest { PlayerId = _playerIds[2], Bet = 30 });
            Assert.That(betResponse.Error, Is.Null);

            // Now everyone has matched, should move to flop
            Assert.That(_game.CardsInPlay.Count, Is.EqualTo(3), "Should have revealed the flop");
        }

        [Test]
        public async Task TestAllInScenario_OnePlayerAllIn()
        {
            await _game.StartAsync();

            // Player 3 goes all-in (995 after posting blinds, so bets 995)
            var betResponse = await _game.PlayerBetRequest(new BetRequest { PlayerId = _playerIds[2], Bet = 1000 });
            Assert.That(betResponse.Error, Is.Null);

            // Player 4 folds
            var foldResponse = await _game.PlayerFoldRequest(new FoldRequest { PlayerId = _playerIds[3] });
            Assert.That(foldResponse.Error, Is.Null);

            // Player 1 folds
            foldResponse = await _game.PlayerFoldRequest(new FoldRequest { PlayerId = _playerIds[0] });
            Assert.That(foldResponse.Error, Is.Null);

            // Player 2 calls (990 more)
            betResponse = await _game.PlayerBetRequest(new BetRequest { PlayerId = _playerIds[1], Bet = 990 });
            Assert.That(betResponse.Error, Is.Null);

            // Should automatically reveal all cards since both players are all-in
            // The game needs time to process the all-in and reveal cards
            var maxWaitTime = 3000; // 3 seconds max
            var waitedTime = 0;
            while (_game.CardsInPlay.Count < 3 && waitedTime < maxWaitTime)
            {
                await Task.Delay(100);
                waitedTime += 100;
            }

            // After all-in, all remaining cards should be revealed
            Assert.That(_game.CardsInPlay.Count, Is.GreaterThanOrEqualTo(3),
                "Should have revealed cards after all-in");
        }

        [Test]
        public async Task TestFlopBetting_CheckAround()
        {
            await _game.StartAsync();

            // Everyone calls pre-flop
            await _game.PlayerCallRequest(new CallRequest { PlayerId = _playerIds[2] });
            await _game.PlayerCallRequest(new CallRequest { PlayerId = _playerIds[3] });
            await _game.PlayerCallRequest(new CallRequest { PlayerId = _playerIds[0] });
            await _game.PlayerCheckRequest(new CheckRequest { PlayerId = _playerIds[1] });

            // Now on the flop - verify flop cards
            Assert.That(_game.CardsInPlay.Count, Is.EqualTo(3), "Should be on the flop");

            // Everyone checks on the flop
            var checkResponse = await _game.PlayerCheckRequest(new CheckRequest { PlayerId = _playerIds[0] });
            Assert.That(checkResponse.Error, Is.Null);

            checkResponse = await _game.PlayerCheckRequest(new CheckRequest { PlayerId = _playerIds[1] });
            Assert.That(checkResponse.Error, Is.Null);

            checkResponse = await _game.PlayerCheckRequest(new CheckRequest { PlayerId = _playerIds[2] });
            Assert.That(checkResponse.Error, Is.Null);

            checkResponse = await _game.PlayerCheckRequest(new CheckRequest { PlayerId = _playerIds[3] });
            Assert.That(checkResponse.Error, Is.Null);

            // Should move to turn
            Assert.That(_game.CardsInPlay.Count, Is.EqualTo(4), "Should have revealed the turn");
        }

        [Test]
        public async Task TestInvalidBet_BelowMinimumRaise()
        {
            await _game.StartAsync();

            // Player 3 raises to 30
            var betResponse = await _game.PlayerBetRequest(new BetRequest { PlayerId = _playerIds[2], Bet = 30 });
            Assert.That(betResponse.Error, Is.Null);

            // Player 4 tries to raise to only 35 (should fail - minimum raise is to 50)
            betResponse = await _game.PlayerBetRequest(new BetRequest { PlayerId = _playerIds[3], Bet = 25 });
            Assert.That(betResponse.Error, Is.Not.Null);
            Assert.That(betResponse.Error, Does.Contain("Insufficient bet"));
        }

        [Test]
        public async Task TestPlayerCannotActOutOfTurn()
        {
            await _game.StartAsync();

            // Player 4 tries to act when it's Player 3's turn
            var response = await _game.PlayerFoldRequest(new FoldRequest { PlayerId = _playerIds[3] });
            Assert.That(response.Error, Is.Not.Null);
            Assert.That(response.Error, Does.Contain("not your turn"));
        }

        [Test]
        public async Task TestBigBlindOption_NoRaise()
        {
            await _game.StartAsync();

            // Everyone just calls the big blind
            await _game.PlayerCallRequest(new CallRequest { PlayerId = _playerIds[2] });
            await _game.PlayerCallRequest(new CallRequest { PlayerId = _playerIds[3] });
            await _game.PlayerCallRequest(new CallRequest { PlayerId = _playerIds[0] });

            // Big blind should have the option to raise or check
            // This is important - the big blind gets to act even though everyone matched their bet
            var checkResponse = await _game.PlayerCheckRequest(new CheckRequest { PlayerId = _playerIds[1] });
            Assert.That(checkResponse.Error, Is.Null);

            // Should move to flop
            Assert.That(_game.CardsInPlay.Count, Is.EqualTo(3), "Should have revealed the flop");
        }

        [Test]
        public async Task TestBigBlindOption_WithRaise()
        {
            await _game.StartAsync();

            // Everyone just calls the big blind
            await _game.PlayerCallRequest(new CallRequest { PlayerId = _playerIds[2] });
            await _game.PlayerCallRequest(new CallRequest { PlayerId = _playerIds[3] });
            await _game.PlayerCallRequest(new CallRequest { PlayerId = _playerIds[0] });

            // Big blind raises to 30
            var betResponse = await _game.PlayerBetRequest(new BetRequest { PlayerId = _playerIds[1], Bet = 20 });
            Assert.That(betResponse.Error, Is.Null);

            // Everyone needs to act again
            await _game.PlayerCallRequest(new CallRequest { PlayerId = _playerIds[2] });
            await _game.PlayerCallRequest(new CallRequest { PlayerId = _playerIds[3] });
            await _game.PlayerCallRequest(new CallRequest { PlayerId = _playerIds[0] });

            // Should move to flop now
            Assert.That(_game.CardsInPlay.Count, Is.EqualTo(3), "Should have revealed the flop");
        }

        [Test]
        public async Task TestSidePots_MultipleAllIns()
        {
            // Create a game with different starting stacks for this test
            var players = _playerIds.Select((id, index) => new PlayerData
            {
                Id = id,
                Name = $"Player{index + 1}"
            }).ToList();

            var createdEvent = new TexasHoldEmCreatedEvent
            {
                Id = Guid.NewGuid(),
                Name = "Test Game - Side Pots",
                StartedTime = DateTimeOffset.Now,
                InitialSeed = 12345,
                Deck = CreateDeck(),
                Players = players,
                StackSize = 1000,
                BigBlindSize = 10,
                NumberOfRounds = 100
            };

            _game = TexasHoldEmGame.Instantiate(createdEvent);

            // Manually adjust stacks through betting/winning to create different sizes
            _game.Players[0] = new TexasHoldEmPlayer(_playerIds[0], "Player1", 50);
            _game.Players[1] = new TexasHoldEmPlayer(_playerIds[1], "Player2", 200);
            _game.Players[2] = new TexasHoldEmPlayer(_playerIds[2], "Player3", 1000);
            _game.Players[3] = new TexasHoldEmPlayer(_playerIds[3], "Player4", 1000);

            await _game.StartAsync();

            // Player 3 raises to 100
            var betResponse = await _game.PlayerBetRequest(new BetRequest { PlayerId = _playerIds[2], Bet = 100 });
            Assert.That(betResponse.Error, Is.Null);

            // Player 4 calls
            await _game.PlayerCallRequest(new CallRequest { PlayerId = _playerIds[3] });

            // Player 1 goes all-in for 45 (50 - 5 small blind)
            betResponse = await _game.PlayerBetRequest(new BetRequest { PlayerId = _playerIds[0], Bet = 45 });
            Assert.That(betResponse.Error, Is.Null);

            // Player 2 goes all-in for 190 (200 - 10 big blind)
            betResponse = await _game.PlayerBetRequest(new BetRequest { PlayerId = _playerIds[1], Bet = 190 });
            Assert.That(betResponse.Error, Is.Null);

            // Player 3 calls the 90 more
            betResponse = await _game.PlayerBetRequest(new BetRequest { PlayerId = _playerIds[2], Bet = 90 });
            Assert.That(betResponse.Error, Is.Null);

            // Player 4 calls
            await _game.PlayerCallRequest(new CallRequest { PlayerId = _playerIds[3] });

            // With multiple players all-in, cards should be revealed automatically
            // Wait for the game to process and reveal cards
            var maxWaitTime = 3000; // 3 seconds max
            var waitedTime = 0;
            while (_game.CardsInPlay.Count < 3 && waitedTime < maxWaitTime)
            {
                await Task.Delay(100);
                waitedTime += 100;
            }

            Assert.That(_game.CardsInPlay.Count, Is.GreaterThanOrEqualTo(3),
                "Should reveal cards with multiple all-ins");
        }

        [Test]
        public async Task TestCompleteHand_AllStreets()
        {
            await _game.StartAsync();

            // Pre-flop: everyone calls
            await _game.PlayerCallRequest(new CallRequest { PlayerId = _playerIds[2] });
            await _game.PlayerCallRequest(new CallRequest { PlayerId = _playerIds[3] });
            await _game.PlayerCallRequest(new CallRequest { PlayerId = _playerIds[0] });
            await _game.PlayerCheckRequest(new CheckRequest { PlayerId = _playerIds[1] });

            Assert.That(_game.CardsInPlay.Count, Is.EqualTo(3), "Should be on flop");

            // Flop: Player 1 bets, others call
            var betResponse = await _game.PlayerBetRequest(new BetRequest { PlayerId = _playerIds[0], Bet = 20 });
            Assert.That(betResponse.Error, Is.Null);
            await _game.PlayerCallRequest(new CallRequest { PlayerId = _playerIds[1] });
            await _game.PlayerCallRequest(new CallRequest { PlayerId = _playerIds[2] });
            await _game.PlayerCallRequest(new CallRequest { PlayerId = _playerIds[3] });

            Assert.That(_game.CardsInPlay.Count, Is.EqualTo(4), "Should be on turn");

            // Turn: everyone checks
            await _game.PlayerCheckRequest(new CheckRequest { PlayerId = _playerIds[0] });
            await _game.PlayerCheckRequest(new CheckRequest { PlayerId = _playerIds[1] });
            await _game.PlayerCheckRequest(new CheckRequest { PlayerId = _playerIds[2] });
            await _game.PlayerCheckRequest(new CheckRequest { PlayerId = _playerIds[3] });

            Assert.That(_game.CardsInPlay.Count, Is.EqualTo(5), "Should be on river");

            // River: Player 1 bets, Player 2 raises, others fold
            betResponse = await _game.PlayerBetRequest(new BetRequest { PlayerId = _playerIds[0], Bet = 50 });
            Assert.That(betResponse.Error, Is.Null);

            betResponse = await _game.PlayerBetRequest(new BetRequest { PlayerId = _playerIds[1], Bet = 100 });
            Assert.That(betResponse.Error, Is.Null);

            await _game.PlayerFoldRequest(new FoldRequest { PlayerId = _playerIds[2] });
            await _game.PlayerFoldRequest(new FoldRequest { PlayerId = _playerIds[3] });

            // Player 1 calls the raise
            betResponse = await _game.PlayerBetRequest(new BetRequest { PlayerId = _playerIds[0], Bet = 50 });
            Assert.That(betResponse.Error, Is.Null);

            // Hand should be complete
            Assert.That(_game.State, Is.EqualTo(GameState.RoundFinished), "Hand should be complete");
        }
    }
}