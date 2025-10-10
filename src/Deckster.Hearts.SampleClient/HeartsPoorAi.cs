using Deckster.Client.Games.Hearts;
using Deckster.Client.Logging;
using Deckster.Core.Games.Common;
using Deckster.Core.Games.Hearts;
using Microsoft.Extensions.Logging;

namespace Deckster.Hearts.SampleClient;

public class HeartsPoorAi
{
    private readonly ILogger _logger;
    private PlayerViewOfGame _view = new();
    private readonly HeartsClient _client;
    private readonly TaskCompletionSource _tcs = new();

    public HeartsPoorAi(HeartsClient client)
    {
        _client = client;
        _logger = Log.Factory.CreateLogger(client.PlayerData.Name);

        client.GameStarted += OnGameStarted;
        client.PassingPhaseStarted += OnPassingPhaseStarted;
        client.AllPlayersPassed += OnAllPlayersPassed;
        client.PlayerPassedCards += OnPlayerPassedCards;
        client.ItsYourTurn += OnItsYourTurn;
        client.ItsPlayersTurn += OnItsPlayersTurn;
        client.PlayerPlayedCard += OnPlayerPlayedCard;
        client.TrickCompleted += OnTrickCompleted;
        client.RoundEnded += OnRoundEnded;
        client.GameEnded += OnGameEnded;
        client.HeartsWereBroken += OnHeartsWereBroken;
    }

    private void OnGameStarted(GameStartedNotification notification)
    {
        _logger.LogInformation("Game started. GameId: {id}", notification.GameId);
        _view = notification.PlayerViewOfGame;
    }

    private void OnPassingPhaseStarted(PassingPhaseStartedNotification notification)
    {
        _logger.LogInformation("Passing phase started. Direction: {direction}", notification.PassDirection);
    }

    private void OnAllPlayersPassed(AllPlayersPassedNotification notification)
    {
        _logger.LogInformation("All players passed. Received cards: {cards}", string.Join(", ", notification.ReceivedCards));
        // Cards will be updated in the next ItsYourTurn notification
    }

    private void OnPlayerPassedCards(PlayerPassedCardsNotification notification)
    {
        _logger.LogDebug("Player {playerId} passed cards", notification.PlayerId);
    }

    private void OnItsPlayersTurn(ItsPlayersTurnNotification notification)
    {
        _logger.LogDebug("It's player {playerId}'s turn", notification.PlayerId);
    }

    private void OnPlayerPlayedCard(PlayerPlayedCardNotification notification)
    {
        _logger.LogInformation("Player {playerId} played {card}", notification.PlayerId, notification.Card);
    }

    private void OnTrickCompleted(TrickCompletedNotification notification)
    {
        _logger.LogInformation("Trick completed. Winner: {winner} ({points} points)",
            notification.WinnerName, notification.Points);
    }

    private void OnRoundEnded(RoundEndedNotification notification)
    {
        _logger.LogInformation("Round ended. Scores:");
        foreach (var score in notification.Scores)
        {
            _logger.LogInformation("  {name}: Round={round}, Total={total}",
                score.PlayerName, score.RoundScore, score.TotalScore);
        }
        if (notification.MoonShooterId != null)
        {
            _logger.LogInformation("Moon shot by {shooter}!", notification.MoonShooterName);
        }
    }

    private void OnGameEnded(GameEndedNotification notification)
    {
        _logger.LogInformation("Game ended! Winner: {winner}", notification.WinnerName);
        _logger.LogInformation("Final scores:");
        foreach (var score in notification.FinalScores)
        {
            _logger.LogInformation("  {name}: {total}", score.PlayerName, score.TotalScore);
        }
        _tcs.SetResult();
    }

    private void OnHeartsWereBroken(HeartsAreBrokenNotification notification)
    {
        _logger.LogInformation("Hearts are broken!");
    }

    private async void OnItsYourTurn(ItsYourTurnNotification notification)
    {
        try
        {
            _view = notification.PlayerViewOfGame;

            // Handle passing phase
            if (_view.PassDirection != PassDirection.None && !_view.HasPassed)
            {
                var cardsToPass = ChooseCardsToPass();
                _logger.LogInformation("Passing cards: {cards}", string.Join(", ", cardsToPass));
                await _client.PassCardsAsync(cardsToPass);
                return;
            }

            // Handle playing phase
            if (_view.IsMyTurn)
            {
                var cardToPlay = ChooseCardToPlay();
                _logger.LogInformation("Playing card: {card}", cardToPlay);
                var result = await _client.PlayCardAsync(cardToPlay);

                if (result.HasError)
                {
                    _logger.LogError("Error playing card: {error}", result.Error);
                }
            }
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error during turn");
        }
    }

    private List<Card> ChooseCardsToPass()
    {
        // Simple strategy: pass highest cards, prioritizing high hearts and Queen of Spades
        var cards = _view.Cards.ToList();
        var cardsToPass = new List<Card>();

        // Pass Queen of Spades if we have it
        var queenOfSpades = cards.Where(c => c.Suit == Suit.Spades && c.Rank == 12).ToList();
        if (queenOfSpades.Any())
        {
            cardsToPass.Add(queenOfSpades.First());
            cards.Remove(queenOfSpades.First());
        }

        // Pass highest hearts
        var hearts = cards.Where(c => c.Suit == Suit.Hearts).OrderByDescending(c => c.Rank).ToList();
        foreach (var heart in hearts.Take(3 - cardsToPass.Count))
        {
            cardsToPass.Add(heart);
            cards.Remove(heart);
        }

        // Fill with highest remaining cards
        while (cardsToPass.Count < 3)
        {
            var highCard = cards.OrderByDescending(c => c.Rank).First();
            cardsToPass.Add(highCard);
            cards.Remove(highCard);
        }

        return cardsToPass;
    }

    private Card ChooseCardToPlay()
    {
        var cards = _view.Cards.ToList();
        var currentTrick = _view.CurrentTrick;

        // If leading (first card in trick)
        if (currentTrick.Count == 0)
        {
            // Must lead with 2 of clubs if we have it (first trick)
            var twoOfClubs = cards.Where(c => c.Suit == Suit.Clubs && c.Rank == 2).ToList();
            if (twoOfClubs.Any())
            {
                return twoOfClubs.First();
            }

            // Try to lead with a safe card (not hearts unless broken, low cards preferred)
            var safeCards = cards.Where(c => c.Suit != Suit.Hearts || _view.HeartsAreBroken).ToList();
            if (safeCards.Any())
            {
                // Lead with lowest safe card
                return safeCards.OrderBy(c => c.Rank).First();
            }

            // If only hearts, lead with lowest heart
            return cards.Where(c => c.Suit == Suit.Hearts).OrderBy(c => c.Rank).First();
        }

        // Following suit
        var leadSuit = currentTrick[0].Card.Suit;
        var sameSuitCards = cards.Where(c => c.Suit == leadSuit).ToList();

        if (sameSuitCards.Any())
        {
            // Play highest card of lead suit (try to avoid winning)
            return sameSuitCards.OrderByDescending(c => c.Rank).First();
        }

        // Can't follow suit - try to dump Queen of Spades or high hearts
        var queenOfSpades = cards.Where(c => c.Suit == Suit.Spades && c.Rank == 12).ToList();
        if (queenOfSpades.Any())
        {
            return queenOfSpades.First();
        }

        var highHearts = cards.Where(c => c.Suit == Suit.Hearts).OrderByDescending(c => c.Rank).ToList();
        if (highHearts.Any())
        {
            return highHearts.First();
        }

        // Otherwise, play highest card to get rid of it
        return cards.OrderByDescending(c => c.Rank).First();
    }

    public Task PlayAsync(CancellationToken cancellationToken)
    {
        cancellationToken.Register(_tcs.SetCanceled);
        return _tcs.Task;
    }
}
