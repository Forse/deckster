using System.Diagnostics.CodeAnalysis;
using Deckster.Core.Collections;
using Deckster.Core.Games.CardsAgainstHumanity;
using Deckster.Core.Games.Common;

namespace Deckster.Games.CardsAgainstHumanity;

public class CardsAgainstHumanityGame : GameObject
{
    public event NotifyPlayer<GameStartedNotification>? GameStarted;
    public event NotifyAll<PlayerPutWhiteCardsNotification>? PlayerPutCard;
    public event NotifyPlayer<PickTheFunniestCardsNotification>? PickTheFunniestCards;
    public event NotifyAll<RoundStartedNotification>? RoundStarted; 
    public event NotifyAll<RoundEndedNotification>? RoundEnded;
    public event NotifyAll<GameEndedNotification>? GameEnded; 
    public event NotifyPlayer<YouGotWhiteCardsNotification>? YouGotWhiteCards; 
    
    public int CurrentCzarIndex { get; set; } 
    public List<BlackCard> BlackPile { get; init; } = [];
    
    private readonly Lock _whitePileLock = new();
    public List<WhiteCard> WhitePile { get; init; } = [];
    public List<WhiteCard> WhiteDiscardPile { get; init; } = [];

    public BlackCard BlackCard => BlackPile.Peek();
    
    public List<CardsAgainstHumanityPlayer> Players { get; init; } = [];
    public CardsAgainstHumanityPlayer CurrentCzar => State == GameState.Finished ? CardsAgainstHumanityPlayer.Null : Players[CurrentCzarIndex];
    
    public IEnumerable<CardsAgainstHumanityPlayer> CurrentOpponents() => Players.Where(p => p != CurrentCzar);
    
    public static CardsAgainstHumanityGame Instantiate(CardsAgainstHumanityCreatedEvent created)
    {
        var game = new CardsAgainstHumanityGame
        {
            Id = created.Id,
            Name = created.Name,
            StartedTime = created.StartedTime,
            Players = created.Players.Select(p => new CardsAgainstHumanityPlayer
            {
                Id = p.Id,
                Name = p.Name,
            }).ToList(),
            Seed = created.InitialSeed,
            BlackPile = created.BlackCards.ToList(),
            WhitePile = created.WhiteCards.ToList(),
        };

        game.Reset();
        return game;
    }

    private void Reset()
    {
        for (var ii=0; ii<10; ii++)
        {
            foreach (var player in Players)
            {
                player.WhiteCards.Add(WhitePile.Pop());
            }
        }
        CurrentCzarIndex = new Random(Seed).Next(0, Players.Count);
    }

    public async Task<EmptyResponse> PickFunniestCards(PickFunniestCardsRequest request)
    {
        EmptyResponse response;
        if (request.PlayerId != CurrentCzar.Id)
        {
            response = new EmptyResponse("You are not the Czar.");
            await RespondAsync(request.PlayerId, response);
            return response;
        }

        if (request.BlackCard.Id != BlackCard.Id)
        {
            response = new EmptyResponse("That's not the correct black card.");
            await RespondAsync(request.PlayerId, response);
            return response;
        }
        
        if (request.FunniestCards.Count != BlackCard.BlankCount)
        {
            response = new EmptyResponse($"You must submit {BlackCard.BlankCount} cards.");
            await RespondAsync(request.PlayerId, response);
            return response;
        }
        
        var winner = CurrentOpponents().FirstOrDefault(p => p.HasPlayedCards(request.FunniestCards));
        if (winner == null)
        {
            response = new EmptyResponse("Noone played those cards.");
            await RespondAsync(request.PlayerId, response);
            return response;
        }
        var blackCard = BlackPile.Pop();
        winner.BlackCards.Add(blackCard);

        await RoundEnded.InvokeOrDefault(() => new RoundEndedNotification
        {
            WinnerId = winner.Id,
            Phrase = blackCard.FormatText(winner.PlayedCards)
        });

        if (State == GameState.Finished)
        {
            response = EmptyResponse.Ok;
            await RespondAsync(request.PlayerId, response);
            await GameEnded.InvokeOrDefault(() => new GameEndedNotification { WinnerId = winner.Id });
            return response;
        }

        foreach (var player in CurrentOpponents())
        {
            WhiteDiscardPile.AddRange(player.PlayedCards.PopAll());
            List<WhiteCard> newCards;
            lock (_whitePileLock)
            {
                newCards = WhiteDiscardPile.PopUpTo(10 - player.WhiteCards.Count);
                player.WhiteCards.AddRange(newCards);
            }
            await YouGotWhiteCards.InvokeOrDefault(player.Id, () => new YouGotWhiteCardsNotification
            {
                WhiteCards = newCards.ToArray()
            });
        }

        response = EmptyResponse.Ok;
        await RespondAsync(request.PlayerId, response);
        
        CurrentCzarIndex = CurrentCzarIndex >= Players.Count - 1 ? 0 : CurrentCzarIndex + 1;
        await NotifyNewRoundAsync();
        
        return response;
    }

    public async Task<PlayerViewOfGame> PlayWhiteCards(PlayWhiteCardsRequest request)
    {
        var playerId = request.PlayerId;

        PlayerViewOfGame response;
        if (!TryGetWhitePlayer(playerId, out var player))
        {
            response = new PlayerViewOfGame { Error = "The Czar cannot put white cards." };
            await RespondAsync(playerId, response);
            return response;
        }

        var expectedCount = BlackCard.BlankCount;
        if (request.WhiteCards.Length != expectedCount)
        {
            response = new PlayerViewOfGame { Error = $"You submitted {request.WhiteCards.Length} cards. You must submit {expectedCount} cards." };
            await RespondAsync(playerId, response);
            return response;
        }

        if (!player.TryPlayCards(request.WhiteCards))
        {
            response = new PlayerViewOfGame { Error = "You don't have all of those cards." };
            await RespondAsync(playerId, response);
            return response;
        }

        response = GetPlayerViewOfGame(player);
        await RespondAsync(playerId, response);
        await PlayerPutCard.InvokeOrDefault(() => new PlayerPutWhiteCardsNotification { PlayerId = player.Id });

        var opponents = CurrentOpponents().ToArray();
        if (opponents.All(p => p.PlayedCards.Count > 0))
        {
            var czar = CurrentCzar;
            await PickTheFunniestCards.InvokeOrDefault(czar.Id, () => new PickTheFunniestCardsNotification
            {
                BlackCard = BlackCard,
                WhiteCards = opponents.Select(p => p.PlayedCards).ToList()
            });
        }
        
        return response;
    }

    private bool TryGetWhitePlayer(Guid playerId, [MaybeNullWhen(false)] out CardsAgainstHumanityPlayer player)
    {
        player = null;
        var p = CurrentOpponents().FirstOrDefault(p => p.Id == playerId);
        if (p == null)
        {
            player = null;
            return false;
        }

        player = p;
        return true;
    }

    protected override GameState GetState() => Players.Any(p => p.BlackCards.Count >= 5) ? GameState.Finished : GameState.Running;

    public override async Task StartAsync()
    {
        foreach (var player in Players)
        {
            await GameStarted.InvokeOrDefault(player.Id, () => new GameStartedNotification
            {
                GameId = Id,
                PlayerViewOfGame = GetPlayerViewOfGame(player)
            });
        }

        await NotifyNewRoundAsync();
    }

    private async Task NotifyNewRoundAsync()
    {
        var czar = CurrentCzar;
        await RoundStarted.InvokeOrDefault(() => new RoundStartedNotification
        {
            CzarPlayerId = czar.Id,
            BlackCard = BlackCard
        });
    }

    private PlayerViewOfGame GetPlayerViewOfGame(CardsAgainstHumanityPlayer player)
    {
        return new PlayerViewOfGame
        {
            WhiteCards = player.WhiteCards.ToArray(),
            OtherPlayers = Players.Where(p => p.Id != player.Id)
                .Select(p => new OtherCardsAgainstHumanityPlayer
                {
                    PlayerId = p.Id,
                    Name = p.Name
                }).ToArray()
        };
    }
}