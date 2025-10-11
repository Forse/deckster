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
    private readonly IAiJudgeService _aiJudgeService;

    private readonly CardsAgainstHumanityClient _client;

    private readonly List<WhiteCard> _whiteCards = [];
    private readonly Dictionary<Guid, OtherCardsAgainstHumanityPlayer> _otherPlayers = [];
    
    public CardsAgainstHumanityPoorAi(CardsAgainstHumanityClient client)
    {
        _client = client;
        _logger = Log.Factory.CreateLogger(client.PlayerData.Name);

        var useAiService = Environment.GetEnvironmentVariable("USE_AI_SERVICE") == "true" || true;
        if (useAiService)
        {
            // Prioritize Copilot, then OpenAI, then random
            var githubToken = Environment.GetEnvironmentVariable("GITHUB_TOKEN");
            var openAiApiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY");
        
            
            if (!string.IsNullOrWhiteSpace(openAiApiKey))
            {
                _aiJudgeService = new OpenAiJudgeService(openAiApiKey, _logger);
            }
            else if (!string.IsNullOrWhiteSpace(githubToken))
            {
                _aiJudgeService = new CopilotJudgeService(githubToken, _logger);
            }
            else
            {
                _aiJudgeService = new RandomJudgeService();
            }    
        }
        else
        {
            _aiJudgeService = new RandomJudgeService();
        }
        
        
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
            
            // Use AI to select the best cards
            var selectedCards = await _aiJudgeService.SelectBestWhiteCardsAsync(
                notification.BlackCard, 
                _whiteCards, 
                notification.BlackCard.BlankCount);
            
            _whiteCards.RemoveAll(selectedCards);
            _logger.LogInformation("Playing phrase '{phrase}'", notification.BlackCard.FormatText(selectedCards.ToList()));
            var response = await _client.PlayWhiteCardsAsync(selectedCards.ToArray());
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
            // Use AI to pick the funniest combination
            var funniestIndex = await _aiJudgeService.PickFunniestCombinationAsync(
                notification.BlackCard, 
                notification.WhiteCards);

            var funniest = await _aiJudgeService.PickFunniestCombinationWithReasoningAsync(notification.BlackCard, notification.WhiteCards);
            
            
            var funniestCards = notification.WhiteCards[funniest.SelectedIndex];
            var alternatives = notification.WhiteCards.Select((c, i) => $"- [{i}] {notification.BlackCard.FormatText(c.ToList())}");
            _logger.LogInformation("Picking the funniest cards:\nAlternatives:\n{alternatives}\nFunniest (index {index}):\n{funniest}", 
                string.Join('\n', alternatives), 
                funniestIndex,
                notification.BlackCard.FormatText(funniestCards.ToList()));
            
            var response = await _client.PickFunniestCardsAsync(new PickFunniestCardsRequest
            {
                BlackCard = notification.BlackCard,
                FunniestCards = funniestCards,
                Reasoning = funniest.Reasoning
            });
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