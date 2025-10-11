using Deckster.Core.Collections;
using Deckster.Core.Games.BigTwo;
using Deckster.Core.Games.Common;
using Deckster.Games.Collections;

namespace Deckster.Games.BigTwo;

public class BigTwoGameCreatedEvent : GameCreatedEvent
{
    public List<PlayerData> Players { get; init; } = [];
    public List<Card> Deck { get; init; } = [];
}

public class BigTwoPlayer
{
    public Guid PlayerId { get; set; }
    public string PlayerName { get; set; } = string.Empty;
    public List<Card> Hand { get; set; } = [];
    
    public int TurnOrder { get; set; }

    public static readonly BigTwoPlayer Null = new()
    {
        PlayerId = Guid.Empty,
        PlayerName = "Ing. Kognito"
    };
}

public class BigTwoGame : GameObject
{
    public event NotifyAll<GameStartedNotification>? GameStarted;
    public event NotifyAll<PlayerPassedNotification>? PlayerPassed;
    public event NotifyAll<PlayerPutCardsNotification>? PlayerPutCards;
    public event NotifyAll<AllOtherPlayersPassedNotification>? AllOtherPlayersPassed;
    public event NotifyAll<GameEndedNotification>? GameEnded;
    public event NotifyPlayer<ItsYourTurnNotification>? ItsYourTurn;
    public event NotifyAll<PlayerIsDoneNotification>? PlayerIsDone;

    public int InitialCardsPerPlayer { get; set; } = 13;
    public int NumberOfPlayers { get; set; } = 4;

    /// <summary>
    /// All the (shuffled) cards in the game
    /// </summary>
    public List<Card> Deck { get; init; } = [];

    /// <summary>
    /// Where players draw cards from
    /// </summary>
    public List<Card> StockPile { get; init; } = new();


    /// <summary>
    /// Where players put cards
    /// </summary>
    public List<Card> DiscardPile { get; init; } = new();

    /// <summary>
    /// All the players
    /// </summary>
    public List<BigTwoPlayer> Players { get; init; } = [];
    public BigTwoPlayer CurrentPlayer { get; private set; } = BigTwoPlayer.Null;

    /// <summary>
    /// List of players who have passed in current round
    /// </summary>
    public List<Guid> PassedPlayers { get; init; } = [];

    /// <summary>
    /// The player who played the last hand (wins the round if all others pass)
    /// </summary>
    public BigTwoPlayer? LastPlayerToPlay { get; private set; }

    protected override GameState GetState()
    {
        // Game is finished when any player has no cards left (first to finish wins)
        return Players.Any(p => p.Hand.Count == 0) ? GameState.Finished : GameState.Running;
    }

    public override async Task StartAsync()
    {
        await InitializeGameAsync();
    }

    //To start or initialize the game
    private async Task InitializeGameAsync()
    {
        //Clear all player cards
        foreach (var player in Players)
        {
            player.Hand.Clear();
        }

        //Clear the discard pile
        DiscardPile.Clear();
        PassedPlayers.Clear();

        //Shuffle the deck
        var random = new Random(Seed);
        var shuffledDeck = Deck.OrderBy(_ => random.Next()).ToList();

        //Add shuffled deck to the dealer
        StockPile.Clear();
        StockPile.AddRange(shuffledDeck);

        //Deal cards to players
        for (var ii = 0; ii < InitialCardsPerPlayer; ii++)
        {
            foreach (var player in Players)
            {
                player.Hand.Add(StockPile.Pop());
            }
        }

        //Notify all players that the game has started
        await GameStarted.InvokeOrDefault(() => new GameStartedNotification { GameId = Id });

        var startingPlayer = GetStartingPlayer();

        //Assign player order
        for (var i = 0; i < Players.Count; i++)
        {
            var player = Players[i];
            player.TurnOrder = i;
        }

        //Set the current player to the starting player
        CurrentPlayer = startingPlayer;

        // Notify the starting player
        await ItsYourTurn.InvokeOrDefault(CurrentPlayer.PlayerId, () => new ItsYourTurnNotification
        {
            PlayerViewOfGame = GetPlayerViewOfGame(CurrentPlayer)
        });
    }

    //This indicates how many cards were played in the current round
    private int NumberOfCardsInRound { get; set; } = 0;

    /// <summary>
    /// True only for the very first play of the game
    /// </summary>
    private bool IsFirstPlayOfGame { get; set; } = true;

    private BigTwoPlayer GetStartingPlayer()
    {
        //The player with the 3 of Diamonds starts
        var lowestCard = new Card(3, Suit.Diamonds);

        var playerWithLowestCard = Players.FirstOrDefault(player => player.Hand.Contains(lowestCard));
        return playerWithLowestCard ?? throw new InvalidOperationException("No player has the 3 of Diamonds");
    }

    public async Task<PlayerViewOfGame> PlayCards(PlayCardsRequest request)
    {
        IncrementSeed();
        var playerId = request.PlayerId;

        //Check if it's the player's turn
        if (playerId != CurrentPlayer.PlayerId)
        {
            var response = new PlayerViewOfGame("It's not your turn.");
            await RespondAsync(playerId, response);
            return response;
        }

        //Check if the player has the cards they are trying to play
        foreach (var card in request.Cards.Where(card => !CurrentPlayer.Hand.Contains(card)))
        {
            var response = new PlayerViewOfGame($"You don't have the card {card}.");
            await RespondAsync(playerId, response);
            return response;
        }

        //Check if the play is valid
        var isValidPlay = IsValidPlay(request.Cards);
        if (!isValidPlay)
        {
            var response = new PlayerViewOfGame("Invalid play.");
            await RespondAsync(playerId, response);
            return response;
        }

        //Set the number of cards in the round if it's the first play of the round
        if (NumberOfCardsInRound == 0)
        {
            NumberOfCardsInRound = request.Cards.Count;
        }

        //If valid, remove the cards from the player's hand and add them to the discard pile
        foreach (var card in request.Cards)
        {
            CurrentPlayer.Hand.Remove(card);
        }
        DiscardPile.Clear();
        DiscardPile.AddRange(request.Cards);

        // Track who played this hand
        LastPlayerToPlay = CurrentPlayer;

        // Mark that first play of game has happened
        IsFirstPlayOfGame = false;

        // Clear passed players list since someone played
        PassedPlayers.Clear();

        var playerView = GetPlayerViewOfGame(CurrentPlayer);
        await RespondAsync(playerId, playerView);

        //Check if the player has won (no cards left)
        if (CurrentPlayer.Hand.Count == 0)
        {
            await PlayerIsDone.InvokeOrDefault(() => new PlayerIsDoneNotification
            {
                PlayerId = CurrentPlayer.PlayerId
            });

            // Check if game is finished
            if (State == GameState.Finished)
            {
                var winner = Players.First(p => p.Hand.Count == 0);
                await GameEnded.InvokeOrDefault(() => new GameEndedNotification
                {
                    Players = Players.Select(p => new PlayerData
                    {
                        Id = p.PlayerId,
                        Name = p.PlayerName
                    }).ToList(),
                    WinnerId = winner.PlayerId,
                    WinnerName = winner.PlayerName
                });
                return playerView;
            }
        }

        // Notify players of the play
        await PlayerPutCards.InvokeOrDefault(() => new PlayerPutCardsNotification
        {
            PlayerId = CurrentPlayer.PlayerId,
            Cards = request.Cards
        });

        //Rotate to the next player
        await MoveToNextPlayerAsync();

        return playerView;
    }

    public async Task<PlayerViewOfGame> Pass(PassRequest request)
    {
        IncrementSeed();
        var playerId = request.PlayerId;

        //Check if it's the player's turn
        if (playerId != CurrentPlayer.PlayerId)
        {
            var response = new PlayerViewOfGame("It's not your turn.");
            await RespondAsync(playerId, response);
            return response;
        }

        // Can't pass on the first play
        if (DiscardPile.Count == 0)
        {
            var response = new PlayerViewOfGame("You can't pass on the first play.");
            await RespondAsync(playerId, response);
            return response;
        }

        PassedPlayers.Add(playerId);

        var playerView = GetPlayerViewOfGame(CurrentPlayer);
        await RespondAsync(playerId, playerView);

        await PlayerPassed.InvokeOrDefault(() => new PlayerPassedNotification
        {
            PlayerId = playerId
        });

        // Check if all other players have passed
        var activePlayers = Players.Where(p => p.Hand.Count > 0).ToList();
        if (PassedPlayers.Count >= activePlayers.Count - 1)
        {
            // Reset for new round
            NumberOfCardsInRound = 0;
            PassedPlayers.Clear();
            DiscardPile.Clear(); // Clear the pile so player must play something

            await AllOtherPlayersPassed.InvokeOrDefault(() => new AllOtherPlayersPassedNotification());

            // The player who won the round (played last hand) gets to play again
            if (LastPlayerToPlay != null && LastPlayerToPlay.Hand.Count > 0)
            {
                CurrentPlayer = LastPlayerToPlay;
                await ItsYourTurn.InvokeOrDefault(CurrentPlayer.PlayerId, () => new ItsYourTurnNotification
                {
                    PlayerViewOfGame = GetPlayerViewOfGame(CurrentPlayer)
                });
            }

            return playerView;
        }

        //Rotate to the next player
        await MoveToNextPlayerAsync();

        return playerView;
    }
    
    private bool IsValidPlay(List<Card> cards)
    {
        if (cards.Count == 0) return false;

        // ONLY the very first play of the game must contain 3 of Diamonds
        if (IsFirstPlayOfGame && !cards.Contains(new Card(3, Suit.Diamonds)))
        {
            return false;
        }

        // New round - any valid combination allowed
        if (NumberOfCardsInRound == 0)
        {
            return IsValidCombination(cards);
        }

        // Must match number of cards in current round
        if (cards.Count != NumberOfCardsInRound)
        {
            return false;
        }

        // Check if play beats current top cards
        return IsValidCombination(cards) && BeatsCurrentPlay(cards);
    }

    private bool IsValidCombination(List<Card> cards)
    {
        return cards.Count switch
        {
            1 => true,
            2 => cards.HaveSameValue(out _),
            3 => cards.HaveSameValue(out _),
            5 => IsValidFiveCardHand(cards),
            _ => false
        };
    }

    private bool BeatsCurrentPlay(List<Card> cards)
    {
        if (DiscardPile.Count == 0) return true;

        return cards.Count switch
        {
            1 => CompareSingleCard(cards[0], DiscardPile[0]) > 0,
            2 or 3 => CompareMultipleCards(cards, DiscardPile) > 0,
            5 => CompareFiveCardHands(cards, DiscardPile) > 0,
            _ => false
        };
    }

    private static int CompareSingleCard(Card card1, Card card2)
    {
        // In Big Two: 2 is highest, then A, K, Q... 3 is lowest
        // Suit order: Diamonds < Clubs < Hearts < Spades
        var rank1 = GetBigTwoRank(card1.Rank);
        var rank2 = GetBigTwoRank(card2.Rank);

        if (rank1 != rank2) return rank1.CompareTo(rank2);

        // Convert enum suits to Big Two suit ordering
        return GetBigTwoSuit(card1.Suit).CompareTo(GetBigTwoSuit(card2.Suit));
    }

    private static int GetBigTwoSuit(Suit suit)
    {
        // Enum order: Clubs=0, Diamonds=1, Hearts=2, Spades=3
        // Big Two order: Diamonds=0, Clubs=1, Hearts=2, Spades=3
        return suit switch
        {
            Suit.Diamonds => 0,
            Suit.Clubs => 1,
            Suit.Hearts => 2,
            Suit.Spades => 3,
            _ => throw new ArgumentOutOfRangeException(nameof(suit))
        };
    }

    private static int CompareMultipleCards(List<Card> cards1, List<Card> cards2)
    {
        // Compare by rank first, then by highest suit
        var rank1 = GetBigTwoRank(cards1[0].Rank);
        var rank2 = GetBigTwoRank(cards2[0].Rank);

        if (rank1 != rank2) return rank1.CompareTo(rank2);

        var maxSuit1 = cards1.Max(c => GetBigTwoSuit(c.Suit));
        var maxSuit2 = cards2.Max(c => GetBigTwoSuit(c.Suit));

        return maxSuit1.CompareTo(maxSuit2);
    }

    private static int CompareFiveCardHands(List<Card> cards1, List<Card> cards2)
    {
        var hand1Type = GetFiveCardHandType(cards1);
        var hand2Type = GetFiveCardHandType(cards2);

        if (hand1Type != hand2Type) return hand1Type.CompareTo(hand2Type);

        // Same type - compare highest card
        var max1 = cards1.Max(c => GetBigTwoRank(c.Rank));
        var max2 = cards2.Max(c => GetBigTwoRank(c.Rank));

        return max1.CompareTo(max2);
    }

    private static int GetBigTwoRank(int rank)
    {
        // 2 is highest (15), A is second (14), then K(13)... 3 is lowest (3)
        return rank == 2 ? 15 : (rank == 1 ? 14 : rank);
    }

    private static int GetFiveCardHandType(List<Card> cards)
    {
        if (IsStraightFlush(cards)) return 5;
        if (IsFourOfAKind(cards)) return 4;
        if (IsFullHouse(cards)) return 3;
        if (IsFlush(cards)) return 2;
        if (IsStraight(cards)) return 1;
        return 0;
    }

    private static bool IsValidFiveCardHand(List<Card> cards)
    {
        if (cards.Count != 5) return false;
        return IsStraight(cards) || IsFlush(cards) || IsFullHouse(cards) || IsFourOfAKind(cards) || IsStraightFlush(cards);
    }

    private static bool IsStraight(List<Card> cards)
    {
        var sortedRanks = cards.Select(c => GetBigTwoRank(c.Rank)).OrderBy(r => r).ToList();
        for (int i = 0; i < sortedRanks.Count - 1; i++)
        {
            if (sortedRanks[i + 1] != sortedRanks[i] + 1) return false;
        }
        return true;
    }

    private static bool IsFlush(List<Card> cards)
    {
        return cards.GroupBy(c => c.Suit).Count() == 1;
    }

    private static bool IsFullHouse(List<Card> cards)
    {
        var groups = cards.GroupBy(c => c.Rank).Select(g => g.Count()).OrderBy(c => c).ToList();
        return groups.SequenceEqual(new[] { 2, 3 });
    }

    private static bool IsFourOfAKind(List<Card> cards)
    {
        return cards.GroupBy(c => c.Rank).Any(g => g.Count() == 4);
    }

    private static bool IsStraightFlush(List<Card> cards)
    {
        return IsStraight(cards) && IsFlush(cards);
    }

    private async Task MoveToNextPlayerAsync()
    {
        var currentIndex = Players.IndexOf(CurrentPlayer);
        int nextIndex;

        // Find next player with cards
        do
        {
            nextIndex = (currentIndex + 1) % Players.Count;
            currentIndex = nextIndex;
        } while (Players[nextIndex].Hand.Count == 0 && Players.Any(p => p.Hand.Count > 0));

        CurrentPlayer = Players[nextIndex];

        await ItsYourTurn.InvokeOrDefault(CurrentPlayer.PlayerId, () => new ItsYourTurnNotification
        {
            PlayerViewOfGame = GetPlayerViewOfGame(CurrentPlayer)
        });
    }

    private PlayerViewOfGame GetPlayerViewOfGame(BigTwoPlayer player)
    {
        return new PlayerViewOfGame
        {
            Cards = player.Hand,
            TopOfPile = DiscardPile.ToList(),
            OtherPlayers = Players
                .Where(p => p.PlayerId != player.PlayerId)
                .Select(p => new OtherBigTwoPlayer
                {
                    PlayerId = p.PlayerId,
                    Name = p.PlayerName,
                    NumberOfCards = p.Hand.Count
                })
                .ToList()
        };
    }

    public static BigTwoGame Instantiate(BigTwoGameCreatedEvent created)
    {
        var game = new BigTwoGame
        {
            Id = created.Id,
            Name = created.Name,
            StartedTime = created.StartedTime,
            Players = created.Players.Select((p, index) => new BigTwoPlayer
            {
                PlayerId = p.Id,
                PlayerName = p.Name,
                TurnOrder = index
            }).ToList(),
            Deck = created.Deck,
            Seed = created.InitialSeed
        };
        return game;
    }
}