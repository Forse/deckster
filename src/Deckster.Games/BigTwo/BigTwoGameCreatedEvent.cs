using Deckster.Core.Games.BigTwo;
using Deckster.Core.Games.Common;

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
    
    public static readonly BigTwoPlayer Null = new()
    {
        PlayerId = Guid.Empty,
        PlayerName = "Ing. Kognito"
    };
}

public class BigTwoGame : GameObject
{
    // public event NotifyPlayer<GameStartedNotification>? GameStarted;
    // public event NotifyAll<PlayerPassedNotification>? PlayerPassed;
    // public event NotifyPlayer<PlayerPutCardsNotification>? PlayerPutCards;
    // public event NotifyPlayer<AllOtherPlayersPassedNotification>? AllOtherPlayersPassed;
    // public event NotifyPlayer<GameEndedNotification>? GameEnded;
    
    public int InitialCardsPerPlayer { get; set; } = 13;
    
    /// <summary>
    /// All the (shuffled) cards in the game
    /// </summary>
    public List<Card> Deck { get; init; } = [];
    
    /// <summary>
    /// Where players put cards
    /// </summary>
    public List<Card> DiscardPile { get; init; } = new();
    
    /// <summary>
    /// All the players
    /// </summary>
    public List<BigTwoPlayer> Players { get; init; } = [];
    protected override GameState GetState()
    {
        throw new NotImplementedException();
    }

    public override Task StartAsync()
    {
        throw new NotImplementedException();
    }

    //To start or restart the game
    private void Restart()
    {
        //Clear all player cards
        foreach (var player in Players)
        {
            player.Hand.Clear();
        }
        
        //Clear the discard pile
        DiscardPile.Clear();
    }
}