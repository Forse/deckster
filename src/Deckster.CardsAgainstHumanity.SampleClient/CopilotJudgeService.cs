using Deckster.Core.Games.CardsAgainstHumanity;
using Microsoft.Extensions.Logging;
using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace Deckster.CardsAgainstHumanity.SampleClient;

public class CopilotJudgeService : IAiJudgeService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger _logger;
    private readonly string _apiKey;
    private readonly string _model;

    public CopilotJudgeService(string githubToken, ILogger logger, string model = "gpt-4o")
    {
        _httpClient = new HttpClient();
        _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {githubToken}");
        _httpClient.DefaultRequestHeaders.Add("User-Agent", "Deckster-CardsAgainstHumanity/1.0");
        _logger = logger;
        _apiKey = githubToken;
        _model = model;
    }

    public async Task<int> PickFunniestCombinationAsync(BlackCard blackCard, List<List<WhiteCard>> whiteCombinations)
    {
        try
        {
            var prompt = BuildJudgePrompt(blackCard, whiteCombinations);
            
            var request = new
            {
                messages = new[]
                {
                    new { role = "system", content = "You are GitHub Copilot, acting as a judge for Cards Against Humanity. Your job is to pick the funniest, most clever, or most outrageous combination. Consider wordplay, timing, absurdity, and shock value. Respond only with the number (0-based index) of the funniest combination." },
                    new { role = "user", content = prompt }
                },
                model = _model,
                max_tokens = 10,
                temperature = 0.7
            };

            var json = JsonSerializer.Serialize(request);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            _logger.LogDebug("Sending prompt to GitHub Copilot: {prompt}", prompt);

            var response = await _httpClient.PostAsync("https://models.inference.ai.azure.com/chat/completions", content);
            
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("GitHub Copilot API returned {statusCode}: {reason}", response.StatusCode, response.ReasonPhrase);
                return Random.Shared.Next(0, whiteCombinations.Count);
            }

            var responseJson = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(responseJson);
            var responseContent = doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            var cleanedContent = CleanAiResponse(responseContent ?? "");
            
            _logger.LogDebug("GitHub Copilot response: {response}", cleanedContent);

            if (int.TryParse(cleanedContent, out var index) && index >= 0 && index < whiteCombinations.Count)
            {
                return index;
            }

            _logger.LogWarning("GitHub Copilot returned invalid index '{content}', falling back to random", cleanedContent);
            return Random.Shared.Next(0, whiteCombinations.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling GitHub Copilot API, falling back to random selection");
            return Random.Shared.Next(0, whiteCombinations.Count);
        }
    }

    public async Task<List<WhiteCard>> SelectBestWhiteCardsAsync(BlackCard blackCard, List<WhiteCard> availableCards, int count)
    {
        try
        {
            var prompt = BuildSelectionPrompt(blackCard, availableCards, count);
            
            var request = new
            {
                messages = new[]
                {
                    new { role = "system", content = $"You are GitHub Copilot, helping play Cards Against Humanity. Pick the {count} funniest white cards that work best with the black card. Consider humor, timing, wordplay, and shock value. Respond with a raw JSON array of the indices (0-based) of the cards you want to play, in the order they should be played." },
                    new { role = "user", content = prompt }
                },
                model = _model,
                max_tokens = 50,
                temperature = 0.8
            };

            var json = JsonSerializer.Serialize(request);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            _logger.LogDebug("Sending selection prompt to GitHub Copilot: {prompt}", prompt);

            var response = await _httpClient.PostAsync("https://models.inference.ai.azure.com/chat/completions", content);
            
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("GitHub Copilot API returned {statusCode}: {reason}", response.StatusCode, response.ReasonPhrase);
                return availableCards.OrderBy(_ => Random.Shared.Next()).Take(count).ToList();
            }

            var responseJson = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(responseJson);
            var responseContent = doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            var cleanedContent = CleanAiResponse(responseContent ?? "");
            
            _logger.LogDebug("GitHub Copilot selection response: {response}", cleanedContent);

            // Try to parse JSON array of indices
            try
            {
                var indices = JsonSerializer.Deserialize<int[]>(cleanedContent);
                if (indices != null && indices.Length == count && 
                    indices.All(i => i >= 0 && i < availableCards.Count) &&
                    indices.Distinct().Count() == indices.Length) // No duplicates
                {
                    return indices.Select(i => availableCards[i]).ToList();
                }
            }
            catch (JsonException)
            {
                // Fallback: try to parse as comma-separated numbers
                var parts = cleanedContent.Split(',', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == count)
                {
                    var indices = new List<int>();
                    foreach (var part in parts)
                    {
                        if (int.TryParse(part.Trim(), out var index) && index >= 0 && index < availableCards.Count)
                        {
                            indices.Add(index);
                        }
                    }
                    
                    if (indices.Count == count && indices.Distinct().Count() == indices.Count)
                    {
                        return indices.Select(i => availableCards[i]).ToList();
                    }
                }
            }

            _logger.LogWarning("GitHub Copilot returned invalid selection '{content}', falling back to random", cleanedContent);
            return availableCards.OrderBy(_ => Random.Shared.Next()).Take(count).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling GitHub Copilot API for card selection, falling back to random");
            return availableCards.OrderBy(_ => Random.Shared.Next()).Take(count).ToList();
        }
    }

    private static string BuildJudgePrompt(BlackCard blackCard, List<List<WhiteCard>> whiteCombinations)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Black Card: \"{blackCard.Text}\"");
        sb.AppendLine();
        sb.AppendLine("Combinations to judge:");
        
        for (int i = 0; i < whiteCombinations.Count; i++)
        {
            var combination = whiteCombinations[i];
            var completedPhrase = blackCard.FormatText(combination);
            sb.AppendLine($"{i}: \"{completedPhrase}\"");
        }
        
        sb.AppendLine();
        sb.AppendLine("Which combination is the funniest? Respond with just the number (0-based index).");
        
        return sb.ToString();
    }

    private static string BuildSelectionPrompt(BlackCard blackCard, List<WhiteCard> availableCards, int count)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Black Card: \"{blackCard.Text}\"");
        sb.AppendLine($"Blanks to fill: {count}");
        sb.AppendLine();
        sb.AppendLine("Available white cards:");
        
        for (int i = 0; i < availableCards.Count; i++)
        {
            sb.AppendLine($"{i}: \"{availableCards[i].Text}\"");
        }
        
        sb.AppendLine();
        sb.AppendLine($"Select {count} cards that would make the funniest combination. Respond with a JSON array of indices, e.g., [1, 5, 2]");
        
        return sb.ToString();
    }

    private static string CleanAiResponse(string content)
    {
        // Remove markdown code block formatting that AI sometimes adds
        content = content.Trim();
        
        // Handle ```json ... ``` format
        if (content.StartsWith("```json") && content.EndsWith("```"))
        {
            content = content.Substring(7, content.Length - 10).Trim();
        }
        // Handle ``` ... ``` format (without language specifier)
        else if (content.StartsWith("```") && content.EndsWith("```"))
        {
            content = content.Substring(3, content.Length - 6).Trim();
        }
        
        return content;
    }

    public void Dispose()
    {
        _httpClient?.Dispose();
    }
}