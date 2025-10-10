using Deckster.Client.Games.CrazyEights;
using Deckster.Client.Logging;
using Deckster.Core.Games.Common;
using Deckster.Core.Games.CrazyEights;
using Microsoft.Extensions.Logging;

namespace Deckster.Modules.CrazyEights.Bots;

public class CrazyEightsPoorAi
{
    private readonly ILogger _logger;
    private int _turn;
    private PlayerViewOfGame _view = new();
    private readonly CrazyEightsClient _client;
    private readonly TaskCompletionSource _tcs = new();

    public CrazyEightsPoorAi(CrazyEightsClient client)
    {
        _client = client;
        _logger = Log.Factory.CreateLogger(client.PlayerData.Name);
        client.PlayerPassed += PlayerPassed;
        client.PlayerDrewCard += PlayerDrewCard;
        client.PlayerPutCard += PlayerPutCard;
        client.PlayerPutEight += PlayerPutEight;
        client.ItsYourTurn += ItsMyTurn;
        client.GameStarted += GameStarted;
        client.GameEnded += GameEnded;
    }

    private void GameStarted(GameStartedNotification notification)
    {
        _logger.LogInformation("Game started. GameId: {id}", notification.GameId);
        _view = notification.PlayerViewOfGame;
    }

    private void GameEnded(GameEndedNotification notification)
    {
        _logger.LogInformation("Game ended. Players: [{players}]", string.Join(", ", notification.Players.Select(p => p.Name)));
        _tcs.TrySetResult();
    }

    private async void ItsMyTurn(ItsYourTurnNotification notification)
    {
        try
        {
            var turn = _turn++;
            try
            {
                var cards = notification.PlayerViewOfGame.Cards;

                _logger.LogDebug("It's my turn. Top: {top} ({suit}). I have: {cards} ({turn})",
                    notification.PlayerViewOfGame.TopOfPile,
                    notification.PlayerViewOfGame.CurrentSuit.Display(),
                    string.Join(", ", cards),
                    turn);

                _view = notification.PlayerViewOfGame;

                if (TryGetCard(out var card))
                {
                    try
                    {
                        _logger.LogInformation("Putting card: {card} ({turn})", card, turn);
                        var response = await _client.PutCardAsync(card);
                        _logger.LogDebug("Result: {result}", response.GetType().Name);
                    }
                    catch (Exception e)
                    {
                        _logger.LogError("{message} ({turn})", e.Message, turn);
                        throw;
                    }

                    return;
                }

                for (var ii = 0; ii < 3; ii++)
                {
                    _logger.LogTrace("Drawing attempt {attempt} ({turn})", ii, turn);
                    card = await _client.DrawCardOrThrowAsync();

                    _logger.LogInformation("Drawing card: {card} ({turn})", card, turn);
                    _view.Cards.Add(card);
                    if (TryGetCard(out card))
                    {
                        try
                        {
                            _logger.LogInformation("Putting card: {card} ({turn})", card, turn);
                            var response = await _client.PutCardAsync(card);
                            _logger.LogDebug("Result: {result}", response.GetType().Name);
                        }
                        catch (Exception e)
                        {
                            _logger.LogError("{message} ({turn})", e.Message, turn);
                            throw;
                        }

                        return;
                    }
                }

                _logger.LogInformation("Passing ({turn})", turn);
                await _client.PassAsync();
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Bot turn failed ({turn})", turn);
                throw;
            }

            _logger.LogDebug("Turn complete ({turn})", turn);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Bot crashed");
        }
    }

    private bool TryGetCard(out Card card)
    {
        _logger.LogTrace("Try get card");
        card = default;
        foreach (var c in _view.Cards.Where(c => c.Rank == _view.TopOfPile.Rank || c.Suit == _view.CurrentSuit))
        {
            card = c;
            return true;
        }

        _logger.LogTrace("Try get card: no");
        return false;
    }

    private void PlayerPutEight(PlayerPutEightNotification notification)
    {
        _logger.LogTrace("{playerId} put eight {card}", notification.PlayerId, notification.Card);
    }

    private void PlayerPutCard(PlayerPutCardNotification notification)
    {
        _logger.LogTrace("{playerId} put {card}", notification.PlayerId, notification.Card);
    }

    private void PlayerDrewCard(PlayerDrewCardNotification notification)
    {
        _logger.LogTrace("Player drew card: {playerId}", notification.PlayerId);
    }

    private void PlayerPassed(PlayerPassedNotification notification)
    {
        _logger.LogTrace("Player passed: {playerId}", notification.PlayerId);
    }

    public Task PlayAsync(CancellationToken cancellationToken)
    {
        cancellationToken.Register(() => _tcs.TrySetCanceled(cancellationToken));
        return _tcs.Task;
    }
}
