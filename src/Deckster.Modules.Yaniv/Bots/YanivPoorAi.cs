using Deckster.Client.Games.Yaniv;
using Deckster.Core.Games.Yaniv;
using Microsoft.Extensions.Logging;

namespace Deckster.Modules.Yaniv.Bots;

public class YanivPoorAi
{
    private readonly TaskCompletionSource _tcs = new();
    private PlayerViewOfGame _view = new();
    private readonly YanivClient _client;
    private readonly ILogger _logger;

    public YanivPoorAi(YanivClient client, ILogger logger)
    {
        _client = client;
        _logger = logger;
        client.RoundStarted += RoundStarted;
        client.RoundEnded += RoundEnded;
        client.ItsYourTurn += ItsMyTurn;
        client.GameEnded += GameEnded;
        client.PlayerPutCards += PlayerPutCards;
        client.Disconnected += Disconnected;
    }

    private void Disconnected(string reason)
    {
        _logger.LogInformation("Disconnected: {reason}", reason);
    }

    private void PlayerPutCards(PlayerPutCardsNotification notification)
    {
        var player = _view.OtherPlayers.FirstOrDefault(p => p.Id == notification.PlayerId);
        if (player == null)
        {
            return;
        }

        _logger.LogInformation("{player} put cards: {cards}", player.Name, string.Join(", ", notification.Cards));
    }

    private void RoundEnded(RoundEndedNotification notification)
    {
        var winner = _view.OtherPlayers.FirstOrDefault(p => p.Id == notification.WinnerPlayerId);
        if (winner != null)
        {
            _logger.LogInformation("Round ended. Winner: {winner}", winner.Name);
        }
        else
        {
            _logger.LogInformation("Round ended. I won!");
        }
    }

    private void GameEnded(GameEndedNotification notification)
    {
        _tcs.TrySetResult();
    }

    private async void ItsMyTurn(ItsYourTurnNotification notification)
    {
        var view = _view;

        if (view.CardsOnHand.SumYanivPoints() <= 5)
        {
            await _client.CallYanivAsync();
            return;
        }

        var cardsToPlay = view.CardsOnHand.GetCardsToPlay();
        var drawn = await _client.PutCardsOrThrowAsync(cardsToPlay, DrawCardFrom.StockPile);
        view.CardsOnHand.Add(drawn);
    }

    private void RoundStarted(RoundStartedNotification notification)
    {
        _view = notification.PlayerViewOfGame;
    }

    public Task PlayAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.Register(_tcs.SetCanceled);
        return _tcs.Task;
    }
}
