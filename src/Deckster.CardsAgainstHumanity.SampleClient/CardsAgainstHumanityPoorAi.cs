using Deckster.Client.Games.CardsAgainstHumanity;
using Deckster.Client.Logging;
using Deckster.Core.Collections;
using Deckster.Core.Games.CardsAgainstHumanity;
using Microsoft.Extensions.Logging;

namespace Deckster.CardsAgainstHumanity.SampleClient;

public class CardsAgainstHumanityPoorAi
{
    private readonly ILogger _logger;
    private readonly TaskCompletionSource _tcs = new();

    private readonly CardsAgainstHumanityClient _client;

    private readonly List<WhiteCard> _whiteCards = [];
    private readonly Dictionary<Guid, OtherCardsAgainstHumanityPlayer> _otherPlayers = [];
    
    public CardsAgainstHumanityPoorAi(CardsAgainstHumanityClient client)
    {
        _client = client;
        _logger = Log.Factory.CreateLogger(client.PlayerData.Name);
        client.GameStarted += GameStarted;
        client.GameEnded += GameEnded;
        client.RoundStarted += RoundStarted;
        client.RoundEnded += RoundEnded;
        client.PickTheFunniestCards += PickTheFunniestCards;
        client.YouGotWhiteCards += AddCards;
    }

    private void AddCards(YouGotWhiteCardsNotification notification)
    {
        _whiteCards.AddRange(notification.WhiteCards);
    }

    private async void RoundStarted(RoundStartedNotification notification)
    {
        try
        {
            if (notification.CzarPlayerId == _client.PlayerData.Id)
            {
                _logger.LogInformation("Round started. I am czar");
                return;
            }
            
            _logger.LogInformation("Round started.\nCzar: {name}\nBlack card: '{phrase}'", GetName(notification.CzarPlayerId), notification.BlackCard.Text);
            var cards = _whiteCards.KnuthShuffle().Take(notification.BlackCard.BlankCount).ToArray();
            _whiteCards.RemoveAll(cards);
            _logger.LogInformation("Playing phrase '{phrase}'", notification.BlackCard.FormatText(cards.ToList()));
            var response = await _client.PlayWhiteCardsAsync(cards);
            if (response.HasError)
            {
                _logger.LogError("Error playing white cards: {error}", response.Error);
                await _client.DisconnectAsync();
            }
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Urk");
            _tcs.SetCanceled();
        }
    }

    private async void PickTheFunniestCards(PickTheFunniestCardsNotification notification)
    {
        try
        {
            var funniestIndex = new Random().Next(0, notification.WhiteCards.Count);
            var funniestCards = notification.WhiteCards[funniestIndex];
            var alternatives = notification.WhiteCards.Select(c => $"- {notification.BlackCard.FormatText(c.ToList())}");
            _logger.LogInformation("Picking the funniest cards:\nAlternatives:\n{alternatives}\nFunniest:\n{funniest}", string.Join('\n', alternatives), notification.BlackCard.FormatText(funniestCards.ToList()));
            var response = await _client.PickFunniestCardsAsync(funniestCards);
            if (response.HasError)
            {
                _logger.LogError("Error picking funniest cards: {error}", response.Error);
                _tcs.SetCanceled();
            }
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Urk");
            _tcs.SetCanceled();
        }
    }

    private void RoundEnded(RoundEndedNotification notification)
    {
        _logger.LogInformation("Round ended.\nWinner: {winner}.\nPhrase: '{phrase}'", GetName(notification.WinnerId), notification.Phrase);
    }
    
    private string GetName(Guid playerId)
    {
        if (playerId == _client.PlayerData.Id)
        {
            return _client.PlayerData.Name;
        }
        return _otherPlayers.TryGetValue(playerId, out var p) ? p.Name : "unknown";
    }

    private void GameEnded(GameEndedNotification notification)
    {
        _logger.LogInformation("Game ended. Winner: {winner}", GetName(notification.WinnerId));
        _tcs.SetResult();
    }

    private void GameStarted(GameStartedNotification notification)
    {
        try
        {
            _whiteCards.AddRange(notification.PlayerViewOfGame.WhiteCards);
            foreach (var player in notification.PlayerViewOfGame.OtherPlayers)
            {
                _otherPlayers[player.PlayerId] = player;
            }
            _logger.LogInformation("Game started. GameId: {id}.\nOther players: {players}", notification.GameId, string.Join(", ", _otherPlayers.Values.Select(v => v.Name)));
            _whiteCards.AddRange(notification.PlayerViewOfGame.WhiteCards);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Argh.");
        }
    }

    public Task PlayAsync(CancellationToken cancellationToken)
    {
        cancellationToken.Register(_tcs.SetCanceled);
        return _tcs.Task;
    }
}