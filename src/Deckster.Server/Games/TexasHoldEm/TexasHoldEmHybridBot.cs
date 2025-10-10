using Deckster.Client.Games.TexasHoldEm;
using Deckster.Core.Games.TexasHoldEm;
using Deckster.Server.AI;

namespace Deckster.Server.Games.TexasHoldEm;

/// <summary>
/// Advanced bot that uses hybrid LLM + traditional AI
/// Runs entirely server-side
/// </summary>
public class TexasHoldEmHybridBot
{
    private readonly ILogger _logger;
    private int _turn;
    private readonly TexasHoldEmClient _client;
    private readonly HybridPokerAI _ai;
    private readonly TaskCompletionSource _tcs = new();

    public TexasHoldEmHybridBot(TexasHoldEmClient client, HybridPokerAI ai, ILogger logger)
    {
        _client = client;
        _ai = ai;
        _logger = logger;

        // Subscribe to game events
        client.PlayerBetted += PlayerBetted;
        client.PlayerAllIn += PlayerAllIn;
        client.PlayerChecked += PlayerChecked;
        client.PlayerFolded += PlayerFolded;
        client.PlayerCalled += PlayerCalled;
        client.NewCardsRevealed += NewCardsRevealed;
        client.RoundStarted += RoundStarted;
        client.RoundEnded += RoundEnded;
        client.ItsYourTurn += ItsMyTurn;
        client.GameStarted += GameStarted;
        client.GameEnded += GameEnded;
    }

    private void GameStarted(GameStartedNotification notification)
    {
        _logger.LogInformation("Game started. GameId: {id}", notification.GameId);
    }

    private void GameEnded(GameEndedNotification notification)
    {
        _logger.LogInformation($"Game ended. Final standings: [{string.Join(", ", notification.Players.Select(p => $"{p.Name}"))}]");
        _tcs.SetResult();
    }

    public Task PlayAsync(CancellationToken cancellationToken)
    {
        cancellationToken.Register(_tcs.SetCanceled);
        return _tcs.Task;
    }

    private async void ItsMyTurn(ItsYourTurnNotification notification)
    {
        var turn = _turn++;
        try
        {
            var view = notification.PlayerViewOfGame;

            _logger.LogDebug("Turn {Turn}: My cards: {Cards}, Community: {Community}",
                turn,
                string.Join(", ", view.Cards.Select(c => c.ToString())),
                string.Join(", ", view.CardsOnTable.Select(c => c.ToString())));

            // Use hybrid AI to make decision
            var decision = await _ai.MakeDecisionAsync(view, CancellationToken.None);

            // Execute decision
            switch (decision.Action)
            {
                case PokerAction.Fold:
                    await _client.PlayerFoldRequestAsync();
                    _logger.LogInformation("Folding");
                    break;

                case PokerAction.Check:
                    await _client.PlayerCheckRequestAsync();
                    _logger.LogInformation("Checking");
                    break;

                case PokerAction.Call:
                    var maxBet = view.OtherPlayers.Any() ? view.OtherPlayers.Max(p => p.CurrentBet) : 0;
                    var callAmount = maxBet - view.CurrentBet;
                    await _client.PlayerBetRequestAsync(callAmount);
                    _logger.LogInformation("Calling ${Amount}", callAmount);
                    break;

                case PokerAction.Bet:
                    await _client.PlayerBetRequestAsync(decision.Amount);
                    _logger.LogInformation("Betting ${Amount}", decision.Amount);
                    break;
            }
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error during turn {Turn}", turn);
            throw;
        }
    }

    private void PlayerBetted(PlayerBettedNotification notification)
    {
        _logger.LogTrace("Player {PlayerId} betted {Bet}", notification.PlayerId, notification.BetSize);
    }

    private void PlayerAllIn(PlayerAllInNotification notification)
    {
        _logger.LogTrace("Player {PlayerId} went all in", notification.PlayerId);
    }

    private void PlayerChecked(PlayerCheckedNotification notification)
    {
        _logger.LogTrace("Player {PlayerId} checked", notification.PlayerId);
    }

    private void PlayerFolded(PlayerFoldedNotification notification)
    {
        _logger.LogTrace("Player {PlayerId} folded", notification.PlayerId);
    }

    private void PlayerCalled(PlayerCalledNotification notification)
    {
        _logger.LogTrace("Player {PlayerId} called", notification.PlayerId);
    }

    private void NewCardsRevealed(NewCardsRevealed notification)
    {
        _logger.LogTrace("New cards revealed: {Cards}", string.Join(", ", notification.Cards.Select(c => c.ToString())));
    }

    private void RoundStarted(NewRoundStartedNotification notification)
    {
        _logger.LogTrace("New round started in game {GameId}", notification.GameId);
    }

    private void RoundEnded(RoundEndedNotification notification)
    {
        var isWinner = notification.WinnerId == _client.PlayerData.Id;
        if (isWinner)
        {
            _logger.LogInformation("🎉 Won ${Winnings} with {Hand}!", notification.Winnings, notification.HandDescription);
        }
        else
        {
            _logger.LogTrace("Round ended. Winner: {Winner} with {Hand}", notification.WinnerName, notification.HandDescription);
        }
    }
}
