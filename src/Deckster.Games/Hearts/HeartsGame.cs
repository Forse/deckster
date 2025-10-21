using Deckster.Core.Collections;
using Deckster.Core.Games.Common;
using Deckster.Core.Games.Hearts;

namespace Deckster.Games.Hearts;

public class HeartsGame : GameObject
{
    public event NotifyPlayer<GameStartedNotification>? GameStarted; 
    public event NotifyPlayer<TimeToExchangeCardsNotification>? TimeToExchangeCards; 
    public event NotifyPlayer<ReceivedCardsNotification>? CardsReceived; 
    public event NotifyAll<WaitingForOpponentNotification>? WaitingForOpponent;
    public event NotifyPlayer<ItsYourTurnNotification>? ItsYourTurn;
    public event NotifyAll<PlayerPutCardNotification>? PlayerPutCard; 
    public event NotifyAll<PlayerWonTrickNotification>? PlayerWonTrick;
    public event NotifyAll<GameOverNotification>? GameOver; 

    public List<HeartsGamePlayer> Players { get; init; } = [];
    public Stack<Card> Deck { get; set; } = [];
    public int RoundNumber { get; set; } = 0;
    public int TrickNumber { get; set; } = 0;
    public Suit? CurrentSuit { get; set; }
    public bool HeartsAreBroken { get; set; } = false;
    public List<(HeartsGamePlayer sender, HeartsGamePlayer receiver, Card[] cards)> CardsForExchange { get; init; } = [];
    public List<PlayedCard> Table { get; init; } = [];
    public Guid? WaitingForPlayerId { get; set; }
    
    
    protected override GameState GetState() => GameState.Running;
    
    public override async Task StartAsync()
    {
        foreach (var player in Players)
        {
            await GameStarted.InvokeOrDefault(player.Id, new GameStartedNotification 
            {
                GameId = Id,
                PlayerViewOfGame = GetPlayerViewOfGame(player)
            });
        }

        foreach (var player in Players)
        {
            await TimeToExchangeCards.InvokeOrDefault(player.Id, new TimeToExchangeCardsNotification
            {
                Direction = Direction.Left,
                PlayerViewOfGame = GetPlayerViewOfGame(player)
            });
        }
    }

    public async Task<ExchangeCardsResponse> ExchangeCardsAsync(ExchangeCardsRequest request)
    {
        var senderIndex = Players.FindIndex(x => x.Id == request.PlayerId);
        if (senderIndex == -1)
        {
            var response = new ExchangeCardsResponse { Error = "You shall not pass!" };
            await RespondAsync(request.PlayerId, response);
            return response;
        }
        
        if (request.Cards.Count != 3)
        {
            var response = new ExchangeCardsResponse { Error = "Three cards or nothing" };
            await RespondAsync(request.PlayerId, response);
            return response;
        }

        if (CardsForExchange.Any(x => x.sender.Id == request.PlayerId))
        {
            var response = new ExchangeCardsResponse { Error = "Hey! Enough now!" };
            await RespondAsync(request.PlayerId, response);
            return response;
        }

        var sender = Players[senderIndex];
        
        if (!sender.Hand.ContainsAll(request.Cards))
        {
            var response = new ExchangeCardsResponse { Error = "No cheating!" };
            await RespondAsync(request.PlayerId, response);
            return response;
        }
        
        var receiver = Players[(senderIndex + 1 + RoundNumber % 3) % 4];
        
        CardsForExchange.Add((sender, receiver, request.Cards.ToArray()));

        if (await ExchangeCardsIfReadyAsync()) 
        {
            var startingPlayer = Players.First(x => x.Hand.Any(c => c is { Rank: 2, Suit: Suit.Clubs }));
            await SetOpeningPlayerAsync(startingPlayer);
        }

        var r = new ExchangeCardsResponse();
        await RespondAsync(request.PlayerId, r);
        return r;
    }

    public async Task<PutCardResponse> PutCardAsync(PutCardRequest request)
    {
        if (WaitingForPlayerId.HasValue && request.PlayerId != WaitingForPlayerId.Value)
        {
            var error = new PutCardResponse { Error = $"Can't play card. Waiting for a opponent"};
            await RespondAsync(request.PlayerId, error);
            return error;
        }
        
        if (Table.Any(x => x.PlayerId == request.PlayerId))
        {
            var error = new PutCardResponse { Error = "Relax mate! You have already placed a card" };
            await RespondAsync(request.PlayerId, error);
            return error;
        }
        
        var isFirstCardOnTable = Table.Count == 0;
        if (TrickNumber == 0 && isFirstCardOnTable && request.Card is not { Rank: 2, Suit: Suit.Clubs })
        {
            var error = new PutCardResponse { Error = "First trick needs to be opened with two of clubs"};
            await RespondAsync(request.PlayerId, error);
            return error;    
        }
        
        if (isFirstCardOnTable && request.Card.Suit == Suit.Hearts && !HeartsAreBroken)
        {
            var error = new PutCardResponse { Error = "Can't play card. Hearts not yet broken."};
            await RespondAsync(request.PlayerId, error);
            return error;
        }

        var player = Players.First(x => x.Id == request.PlayerId);
        var playingDifferentSuit = CurrentSuit.HasValue && CurrentSuit != request.Card.Suit;

        if (playingDifferentSuit && player.HasSuitOnHand(CurrentSuit!.Value))
        {
            var error = new PutCardResponse { Error = $"You must play {CurrentSuit.ToString()}!"};
            await RespondAsync(request.PlayerId, error);
            return error;
        }
        
        if (!player.Hand.Remove(request.Card))
        {
            var error = new PutCardResponse { Error = "No cheating! That's not your card"};
            await RespondAsync(request.PlayerId, error);
            return error;
        }

        if (isFirstCardOnTable)
            CurrentSuit = request.Card.Suit;

        HeartsAreBroken |= (playingDifferentSuit && request.Card.Suit == Suit.Hearts); 
        
        Table.Add(new PlayedCard {
            PlayerId = request.PlayerId,
            Card = request.Card
        });
        
        await PlayerPutCard.InvokeOrDefault(new PlayerPutCardNotification {
            PlayerId = request.PlayerId,
            Card     = request.Card
        });

        var response = new PutCardResponse { PlayerViewOfGame = GetPlayerViewOfGame(player) };
        await RespondAsync(request.PlayerId, response);
        
        if (WaitingForPlayerId.HasValue)
        {
            WaitingForPlayerId = null;

            foreach (var otherPlayer in Players.Where(x => x.Id != request.PlayerId))
            {
                await ItsYourTurn.InvokeOrDefault(otherPlayer.Id, new ItsYourTurnNotification
                {
                    PlayerViewOfGame = GetPlayerViewOfGame(otherPlayer)
                });
            }
        }
        else if (Table.Count == 4)
        {
            var winnerTrick = Table
                .Where(x => x.Card.Suit == CurrentSuit!.Value)
                .OrderByDescending(x => x.Card.Rank)
                .First();

            var winner = GetPlayer(winnerTrick.PlayerId);

            WaitingForPlayerId = winner.Id;

            var points = Table
                .Select(x => (x.Card.Suit, x.Card.Rank) switch {
                    (Suit.Hearts, _) => 1,
                    (Suit.Spades, 12) => 13,
                    _ => 0
                }).Sum();
            
            winner.Points += points;
            winner.CardsWon.AddRange(Table.Select(x => x.Card).ToList());
            TrickNumber++;

            await PlayerWonTrick.InvokeOrDefault(new PlayerWonTrickNotification
            {
                Player = GetOtherPlayer(winner),
                PointsAdded = points
            });
            
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"Winner Round#{RoundNumber},Trick#{TrickNumber}: {winner.Name}, +{points} points, total {winner.Points}");
            Console.ResetColor();
            
            Table.Clear();
            CurrentSuit = null;

            if (TrickNumber < 13)
            {
                await SetOpeningPlayerAsync(winner, true);    
            }
            else
            {
                TrickNumber = 0;
                RoundNumber++;

                var standings = Players.OrderByDescending(x => x.Points).ToArray(); 
                var looser    = standings.FirstOrDefault(x => x.Points > 100);
                if (looser != null)
                {
                    Console.WriteLine("Results:");
                    foreach (var p in standings)
                        Console.WriteLine("Player: {0} {1} {2}", p.Name, p.Points, p == looser ? "[looser]" : "");

                    await GameOver.InvokeOrDefault(new GameOverNotification 
                    {
                        Results = Players.Select(GetOtherPlayer).ToList() 
                    });
                    
                    return response;
                }
                
                Deck = new Stack<Card>(Players.SelectMany(x => x.CardsWon).ToList().KnuthShuffle(Seed));
                DealCards();

                foreach (var p in Players)
                {
                    p.CardsWon.Clear();
                    
                    await TimeToExchangeCards.InvokeOrDefault(p.Id, new TimeToExchangeCardsNotification
                    {
                        Direction = (Direction)(RoundNumber % 3),
                        PlayerViewOfGame = GetPlayerViewOfGame(p)
                    });    
                }
            }
        }
        
        return response;
    }
    
    private async Task SetOpeningPlayerAsync(HeartsGamePlayer player, bool revealPlayer = false)
    {
        WaitingForPlayerId = player.Id;

        await WaitingForOpponent.InvokeOrDefault(new WaitingForOpponentNotification
        {
            PlayerId = revealPlayer ? player.Id : null
        });
        
        await ItsYourTurn.InvokeOrDefault(player.Id, new ItsYourTurnNotification 
        {
            PlayerViewOfGame = GetPlayerViewOfGame(player)
        });
    }
    
    private async ValueTask<bool> ExchangeCardsIfReadyAsync()
    {
        if (CardsForExchange.Count != 4)
            return false; // not ready
        
        foreach (var playersPassedCard in CardsForExchange)
        {
            playersPassedCard.sender.Hand.RemoveAll(playersPassedCard.cards);
            playersPassedCard.receiver.Hand.AddRange(playersPassedCard.cards);    
        }
        
        foreach (var playersPassedCard in CardsForExchange)
        {
            var notification = new ReceivedCardsNotification
            {
                NewCards         = playersPassedCard.cards,
                SenderId         = playersPassedCard.sender.Id,
                PlayerViewOfGame = GetPlayerViewOfGame(playersPassedCard.receiver)
            };
            
            await CardsReceived.InvokeOrDefault(playersPassedCard.receiver.Id, notification);
        }
        
        CardsForExchange.Clear();
        return true;
    }
    
    private PlayerViewOfGame GetPlayerViewOfGame(HeartsGamePlayer player)
    {
        var index = Players.IndexOf(player);
        var left  = Players[(index + 1) % Players.Count];
        var above = Players[(index + 2) % Players.Count];
        var right = Players[(index + 3) % Players.Count];
        
        return new PlayerViewOfGame
        {
            TrickNumber     = TrickNumber,
            CurrentSuit     = CurrentSuit,
            Table           = Table,
            HeartsAreBroken = HeartsAreBroken,
            Points          = player.Points,
            Hand            = player.Hand,
            Left            = GetOtherPlayer(left),
            Above           = GetOtherPlayer(above),
            Right           = GetOtherPlayer(right)
        };
    }
    
    private HeartsGamePlayer GetPlayer(Guid id) => Players.First(x => x.Id == id);

    private static OtherHeartsPlayer GetOtherPlayer(HeartsGamePlayer player)
    {
        return new OtherHeartsPlayer
        {
            Name          = player.Name,
            Points        = player.Points,
            NumberOfCards = player.Hand.Count,
            PlayerId      = player.Id,
        };
    }

    public void DealCards()
    {
        var index = 0;
        while (Deck.TryPop(out var card))
        {
            Players[index].Hand.Add(card);
            index = (index + 1) % Players.Count;
        }
    }
}