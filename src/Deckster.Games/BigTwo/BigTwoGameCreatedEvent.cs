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
    // public event NotifyAll<PlayerPassedNotification>? PlayerPassed;
    public event NotifyPlayer<PlayerPutCardsNotification>? PlayerPutCards;
    // public event NotifyPlayer<AllOtherPlayersPassedNotification>? AllOtherPlayersPassed;
    // public event NotifyPlayer<GameEndedNotification>? GameEnded;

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

    protected override GameState GetState()
    {
        throw new NotImplementedException();
    }

    public override Task StartAsync()
    {
        throw new NotImplementedException();
    }

    //To start or restart the game
    private async Task Restart()
    {
        //Clear all player cards
        foreach (var player in Players)
        {
            player.Hand.Clear();
        }

        //Clear the discard pile
        DiscardPile.Clear();
        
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
        await GameStarted.InvokeOrDefault(()=>new  GameStartedNotification { GameId = Id, });
        
        var startingPlayer = GetStartingPlayer();
        
        //Assign player order
        for (var i = 0; i < Players.Count; i++)
        {
            var player = Players[i];
            player.TurnOrder = (i - startingPlayer.TurnOrder + Players.Count) % Players.Count;
        }

        //Set the current player to the starting player
        CurrentPlayer = startingPlayer;
    }

    //This indicates how many cards were played in the current round
    private int NumberOfCardsInRound { get; set; } = 0;

    private BigTwoPlayer GetStartingPlayer()
    {
        //The player with the 3 of Diamonds starts
        var lowestCard = new Card(3, Suit.Diamonds);
        
        var playerWithLowestCard = Players.FirstOrDefault(player => player.Hand.Contains(lowestCard));
        return playerWithLowestCard ?? throw new InvalidOperationException("No player has the 3 of Diamonds");
    }

    private async Task<PlayerViewOfGame> PlayHand(PlayCardsRequest request)
    {
        //Check if it's the player's turn
        if (request.PlayerId != CurrentPlayer.PlayerId)
        {
            return new PlayerViewOfGame{Error = "It's not your turn."};
        }
        
        //Check if the player has the cards they are trying to play
        foreach (var card in request.Cards.Where(card => !CurrentPlayer.Hand.Contains(card)))
        {
            return new PlayerViewOfGame{Error = $"You don't have the card {card}."};
        }
        
        //Check if the play is valid
        var isValidPlay = IsValidPlay(request.Cards);
        if (!isValidPlay) 
        {
            return new PlayerViewOfGame{Error = "Invalid play."};
        }
        
        //Set the number of cards in the round if it's the first play of the round
        if(NumberOfCardsInRound == 0) NumberOfCardsInRound = request.Cards.Count;
        
        //If valid, remove the cards from the player's hand and add them to the discard pile
        
        //Check if the player has won (no cards left)
        
        //Rotate to the next player
        
        // Notify players of the play
        await PlayerPutCards.InvokeOrDefault(CurrentPlayer.PlayerId,() => new PlayerPutCardsNotification
        {
            PlayerId = CurrentPlayer.PlayerId,
            Cards = request.Cards
        });
        return new PlayerViewOfGame();
    }
    
    private bool IsValidPlay(List<Card> cards)
    {
        // Implement the logic to check if the play is valid according to Big Two rules
        if (NumberOfCardsInRound == 0)
        {
            // This indicates a new round, any valid play is allowed
            //Single card case
            if (cards.Count == 1) return true; 

            //Two card case
            if (cards.Count == 2) return cards.HaveSameValue(out _); 
            
            //Three card case
            if (cards.Count == 3) return cards.HaveSameValue(out _); 
            
            //FIve card handling
            if (cards.Count == 5) return IsValidFiveCardHand(cards);

            return false; //If we have come this far, it's an invalid play
        }
        
        // Subsequent plays must match the number of cards played in the round
        
        var numberOfCardsInRound = NumberOfCardsInRound == 0 ? cards.Count : NumberOfCardsInRound;
        return true;
    }
    
    private static bool IsValidFiveCardHand(List<Card> cards)
    {
        // Implement the logic to check if the five-card hand is valid according to Big Two rules
        if (cards.Count != 5) return false;
        
        //Check for straight
        var orderedCards = cards.Select(i => i.Rank).Distinct().Order().ToList();
        var start = orderedCards.First();
        var isStraight =  orderedCards.SequenceEqual(Enumerable.Range(start, orderedCards.Count));
        
        //Check for flush
        var suits = cards.GroupBy(i => i.Suit).ToList();
        var isFlush = suits.Any(i => i.Count() == 5);
        
        //Check for full house
        var groups = cards.GroupBy(i => i.Rank).ToList();
        var pairs = groups.Where(g => g.Count() == 2);
        var threeEquals = groups.Where(g => g.Count() == 3);
        var isFullHouse = pairs.Count() == 1 && threeEquals.Count() == 1;
        
        //Check for four of a kind
        var fourEquals = groups.Where(g => g.Count() == 4);
        var isFourOfAKind = fourEquals.Count() == 1;
        
        //Check for straight flush
        var isStraightFlush = isStraight && isFlush;
        
        return isStraight || isFlush || isFullHouse || isFourOfAKind || isStraightFlush;
    }
}