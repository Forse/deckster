using System.Text;
using System.Text.Json;
using Deckster.Client.Games.Hearts;
using Deckster.Client.Logging;
using Deckster.Core.Games.Common;
using Deckster.Core.Games.Hearts;
using Microsoft.Extensions.Logging;

namespace Deckster.Hearts.SampleClient;

public class HeartsPoorAi
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly HeartsClient _client;
    private readonly ILogger<HeartsPoorAi> _logger = Log.Factory.CreateLogger<HeartsPoorAi>();
    private readonly TaskCompletionSource _tcs = new();
    private PlayerViewOfGame? _view;

    public HeartsPoorAi(HeartsClient client)
    {
        _client                     =  client;
        _client.GameStarted         += GameStarted;
        _client.Disconnected        += Disconnected;
        _client.TimeToExchangeCards += TimeToExchangeCards;
        _client.CardsReceived       += CardsReceived;
        _client.ItsYourTurn         += ItsYourTurn; 
        _client.WaitingForOpponent  += WaitingForOpponent;
        _client.PlayerPutCard       += PlayerPutCard;
        _client.PlayerWonTrick      += PlayerWonTrick;
        _client.GameOver            += GameOver;
    }

    private void GameOver(GameOverNotification notification)
    {
        var results = notification.Results.OrderBy(x => x.Points).ToList();
        var sb = new StringBuilder();
        sb.AppendLine("Game over!");
        sb.AppendLine("Results: ");
        
        for (var i = 0; i < results.Count; i++)
        {
            sb.Append($"#{i + 1} {results[i].Name}, {results[i].Points} points");
            if (i == 0)
                sb.Append(" [WINNER]");
            sb.Append(" | ");
            sb.AppendLine();
        }

        _logger.LogInformation(sb.ToString());
    }

    public Task PlayAsync(CancellationToken cancellationToken)
    {
        cancellationToken.Register(_tcs.SetCanceled);
        return _tcs.Task;
    }
    
    private void GameStarted(GameStartedNotification notification)
    {
        _logger.LogInformation("[{PlayerDataName}] Game started", _client.PlayerData.Name);
        Console.WriteLine(JsonSerializer.Serialize(notification.PlayerViewOfGame, JsonOptions));
        _view = notification.PlayerViewOfGame;
    }
    
    private async void TimeToExchangeCards(TimeToExchangeCardsNotification notification)
    {
        try
        {
            _view = notification.PlayerViewOfGame;
        
            var cardsToPass = _view.Hand
                .OrderByDescending(x => x.Rank)
                .Take(3)
                .ToList();

            _logger.LogInformation("[{PlayerDataName}] gave {Cards} Direction={Direction}", 
                _client.PlayerData.Name,
                string.Join(",", cardsToPass),
                notification.Direction.ToString());
        
            await _client.ExchangeCardsAsync(new ExchangeCardsRequest 
            {
                Cards = cardsToPass
            });
        }
        catch (Exception e)
        {
            // o.O
            _logger.LogError(e, "Error while passing cards");
        }
    }

    private void CardsReceived(ReceivedCardsNotification notification)
    {
        _view = notification.PlayerViewOfGame;

        var sender = _view.GetOtherPlayer(notification.SenderId);
        
        _logger.LogInformation("[{PlayerDataName}] received these cards {Cards} from {SenderId}", 
            _client.PlayerData.Name,
            string.Join(",", notification.NewCards),
            sender?.Name);
    }

    private void WaitingForOpponent(WaitingForOpponentNotification obj)
    {
        if (obj.PlayerId == _client.PlayerData.Id)
            return;
        
        _view?.Table.Clear(); 
        
        var opponent = obj.PlayerId.HasValue ? _view?.GetOtherPlayer(obj.PlayerId.Value) : null;
        _logger.LogInformation("[{PlayerDataName}] Waiting for Opponent {Opponent}", _client.PlayerData.Name, opponent?.Name ?? "Unknown");
    }

    private async void ItsYourTurn(ItsYourTurnNotification notification)
    {
        try
        {
            _view = notification.PlayerViewOfGame;
            
            
            var sortedHand = _view.Hand.OrderBy(x => x.Rank).ToArray();

            Card card;
            if (notification.PlayerViewOfGame.TrickNumber == 0 && _view.Table.Count == 0) 
            {
                card = sortedHand.First(x => x is { Rank: 2, Suit: Suit.Clubs });
            }
            else
            {
                card = sortedHand.FirstOrDefault(c => c.Suit == _view.CurrentSuit);
                
                if (card == default)
                {
                    card = (!_view.HeartsAreBroken && _view.Table.Count == 0) 
                        ? sortedHand.First(x => x.Suit != Suit.Hearts) 
                        : sortedHand.First();
                }
            }
            
            _logger.LogInformation("[{PlayerDataName}] It is my turn!. Hand: {Hand}, I play {Card}",
                _client.PlayerData.Name, 
                string.Join(",", _view.Hand.OrderBy(x =>x.Suit).ThenBy(x => x.Rank)),
                card);
            
            var response = await _client.PutCardAsync(card);

            if (response.HasError)
            {
                _logger.LogError(response.Error);
            }
            else if (response.PlayerViewOfGame != null)
            {
                _view = response.PlayerViewOfGame;
                
                _logger.LogInformation("[{PlayerDataName}] Card has been played. This is how I see the table: {Table}",
                    _client.PlayerData.Name,
                    string.Join(", ", _view.Table.Select(x => x.Card.ToString())));
            }
                
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error while placing card");
        }
    }
    
    
    private void PlayerPutCard(PlayerPutCardNotification player)
    {
        if (_view == null)
        {
            _logger.LogWarning("[{PlayerDataName}] Help, Im blind!", _client.PlayerData.Name);
            return;
        }
        
        if (player.PlayerId == _client.PlayerData.Id)
            return;
        
        _view.Table.Add(new PlayedCard 
        {
            PlayerId = player.PlayerId,
            Card     = player.Card
        });
        
        var otherPlayer = _view.GetOtherPlayer(player.PlayerId);
        var table       = string.Join(",", _view.Table.Select(x => x.Card));
        
        _logger.LogInformation(
            "[{PlayerDataName}] Player {OtherPlayerName} put card {PlayerCard}. Table={Table}", 
            _client.PlayerData.Name,
            otherPlayer?.Name,
            player.Card,
            table);
    }
    
    private void PlayerWonTrick(PlayerWonTrickNotification notification)
    {
        var who = notification.Player.PlayerId == _client.PlayerData.Id 
            ? $"{_client.PlayerData.Name} (me)" 
            : notification.Player.Name;
        
        _logger.LogInformation(
            "[{PlayerDataName}] Player {Player} won trick and received {Points} points",
            _client.PlayerData.Name,
            who,
            notification.PointsAdded);
    }

    
    private void Disconnected(string reason)
    {
        _logger.LogInformation("Disconnected: {Reason}", reason);
        _tcs.SetCanceled();
    }
}