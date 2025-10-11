using Deckster.Core.Games.CardsAgainstHumanity;
using Microsoft.Extensions.Logging;
using OpenAI;
using OpenAI.Chat;
using System.Text;
using System.Text.Json;

namespace Deckster.CardsAgainstHumanity.SampleClient;

public class OpenAiJudgeService : IAiJudgeService
{
    private readonly OpenAIClient _openAiClient;
    private readonly ILogger _logger;
    private readonly ChatClient _chatClient;

    public OpenAiJudgeService(string apiKey, ILogger logger, string model = "gpt-4o-mini")
    {
        _openAiClient = new OpenAIClient(apiKey);
        _chatClient = _openAiClient.GetChatClient(model);
        _logger = logger;
    }

    public async Task<int> PickFunniestCombinationAsync(BlackCard blackCard, List<List<WhiteCard>> whiteCombinations)
    {
        try
        {
            var prompt = BuildJudgePrompt(blackCard, whiteCombinations);
            
            var messages = new List<ChatMessage>
            {
                new SystemChatMessage("You are a judge for Cards Against Humanity. Your job is to pick the funniest, most clever, or most outrageous combination. Consider wordplay, timing, absurdity, and shock value. Respond only with the number (0-based index) of the funniest combination."),
                new UserChatMessage(prompt)
            };

            _logger.LogDebug("Sending prompt to AI: {prompt}", prompt);

            var response = await _chatClient.CompleteChatAsync(messages);
            var content = CleanAiResponse(response.Value.Content[0].Text);
            
            _logger.LogDebug("AI response: {response}", content);

            if (int.TryParse(content, out var index) && index >= 0 && index < whiteCombinations.Count)
            {
                return index;
            }

            _logger.LogWarning("AI returned invalid index '{content}', falling back to random", content);
            return Random.Shared.Next(0, whiteCombinations.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling OpenAI API, falling back to random selection");
            return Random.Shared.Next(0, whiteCombinations.Count);
        }
    }

    public async Task<List<WhiteCard>> SelectBestWhiteCardsAsync(BlackCard blackCard, List<WhiteCard> availableCards, int count)
    {
        try
        {
            var prompt = BuildSelectionPrompt(blackCard, availableCards, count);
            
            var messages = new List<ChatMessage>
            {
                new SystemChatMessage($"You are an AI playing Cards Against Humanity. Pick the {count} funniest white cards that work best with the black card. Consider humor, timing, wordplay, and shock value. Respond with a raw JSON array of the indices (0-based) of the cards you want to play, in the order they should be played."),
                new UserChatMessage(prompt)
            };

            _logger.LogDebug("Sending selection prompt to AI: {prompt}", prompt);

            var response = await _chatClient.CompleteChatAsync(messages);
            var content = CleanAiResponse(response.Value.Content[0].Text);
            
            _logger.LogDebug("AI selection response: {response}", content);

            // Try to parse JSON array of indices
            try
            {
                var indices = JsonSerializer.Deserialize<int[]>(content);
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
                var parts = content.Split(',', StringSplitOptions.RemoveEmptyEntries);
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

            _logger.LogWarning("AI returned invalid selection '{content}', falling back to random", content);
            return availableCards.OrderBy(_ => Random.Shared.Next()).Take(count).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling OpenAI API for card selection, falling back to random");
            return availableCards.OrderBy(_ => Random.Shared.Next()).Take(count).ToList();
        }
    }

    public async Task<JudgeResult> PickFunniestCombinationWithReasoningAsync(BlackCard blackCard, List<List<WhiteCard>> whiteCombinations)
    {
        try
        {
            var prompt = BuildJudgePromptWithReasoning(blackCard, whiteCombinations);
            
            var messages = new List<ChatMessage>
            {
                new SystemChatMessage("You are a judge for Cards Against Humanity. Your job is to pick the funniest, most clever, or most outrageous combination. Consider wordplay, timing, absurdity, and shock value. Respond with a JSON object containing 'index' (0-based) and 'reasoning' explaining why you chose this combination."),
                new UserChatMessage(prompt)
            };

            _logger.LogDebug("Sending reasoning prompt to AI: {prompt}", prompt);

            var response = await _chatClient.CompleteChatAsync(messages);
            var content = CleanAiResponse(response.Value.Content[0].Text);
            
            _logger.LogDebug("AI reasoning response: {response}", content);

            try
            {
                var result = JsonSerializer.Deserialize<JsonElement>(content);
                if (result.TryGetProperty("selectedIndex", out var indexElement) && 
                    result.TryGetProperty("reasoning", out var reasoningElement))
                {
                    var index = indexElement.GetInt32();
                    var reasoning = reasoningElement.GetString() ?? "No reasoning provided";
                    
                    if (index >= 0 && index < whiteCombinations.Count)
                    {
                        return new JudgeResult
                        {
                            SelectedIndex = index,
                            Reasoning = reasoning
                        };
                    }
                }
            }
            catch (JsonException)
            {
                // Fallback: try to extract just a number and provide default reasoning
                if (int.TryParse(content, out var fallbackIndex) && fallbackIndex >= 0 && fallbackIndex < whiteCombinations.Count)
                {
                    return new JudgeResult
                    {
                        SelectedIndex = fallbackIndex,
                        Reasoning = null
                    };
                }
            }

            _logger.LogWarning("AI returned invalid reasoning response '{content}', falling back to random", content);
            return new JudgeResult
            {
                SelectedIndex = Random.Shared.Next(0, whiteCombinations.Count),
                Reasoning = "random"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling OpenAI API for reasoning, falling back to random selection");
            return new JudgeResult
            {
                SelectedIndex = Random.Shared.Next(0, whiteCombinations.Count),
                Reasoning = "random"
            };
        }
    }

    public async Task<SelectionResult> SelectBestWhiteCardsWithReasoningAsync(BlackCard blackCard, List<WhiteCard> availableCards, int count)
    {
        try
        {
            var prompt = BuildSelectionPromptWithReasoning(blackCard, availableCards, count);
            
            var messages = new List<ChatMessage>
            {
                new SystemChatMessage($"You are an AI playing Cards Against Humanity. Pick the {count} funniest white cards that work best with the black card. Consider humor, timing, wordplay, and shock value. Respond with a JSON object containing 'selectedCards' (array of 0-based indices) and 'reasoning' explaining your strategy."),
                new UserChatMessage(prompt)
            };

            _logger.LogDebug("Sending selection reasoning prompt to AI: {prompt}", prompt);

            var response = await _chatClient.CompleteChatAsync(messages);
            var content = CleanAiResponse(response.Value.Content[0].Text);
            
            _logger.LogDebug("AI selection reasoning response: {response}", content);

            try
            {
                var result = JsonSerializer.Deserialize<JsonElement>(content);
                if (result.TryGetProperty("selectedCards", out var indicesElement) && 
                    result.TryGetProperty("reasoning", out var reasoningElement))
                {
                    var indices = indicesElement.EnumerateArray().Select(x => x.GetInt32()).ToArray();
                    var reasoning = reasoningElement.GetString() ?? "No reasoning provided";
                    
                    if (indices.Length == count && 
                        indices.All(i => i >= 0 && i < availableCards.Count) &&
                        indices.Distinct().Count() == indices.Length)
                    {
                        return new SelectionResult
                        {
                            SelectedCards = indices.Select(i => availableCards[i]).ToList(),
                            Reasoning = reasoning
                        };
                    }
                }
            }
            catch (JsonException)
            {
                // Fallback: try original JSON array parsing
                try
                {
                    var indices = JsonSerializer.Deserialize<int[]>(content);
                    if (indices != null && indices.Length == count && 
                        indices.All(i => i >= 0 && i < availableCards.Count) &&
                        indices.Distinct().Count() == indices.Length)
                    {
                        return new SelectionResult
                        {
                            SelectedCards = indices.Select(i => availableCards[i]).ToList(),
                            Reasoning = "AI selected cards but didn't provide specific reasoning."
                        };
                    }
                }
                catch (JsonException) { }
            }

            _logger.LogWarning("AI returned invalid selection reasoning '{content}', falling back to random", content);
            return new SelectionResult
            {
                SelectedCards = availableCards.OrderBy(_ => Random.Shared.Next()).Take(count).ToList(),
                Reasoning = "Random selection due to AI parsing error."
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling OpenAI API for selection reasoning, falling back to random");
            return new SelectionResult
            {
                SelectedCards = availableCards.OrderBy(_ => Random.Shared.Next()).Take(count).ToList(),
                Reasoning = "Random selection due to AI service error."
            };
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

    private static string BuildJudgePromptWithReasoning(BlackCard blackCard, List<List<WhiteCard>> combinations)
    {
        var sb = new StringBuilder();
        sb.AppendLine("You are a Cards Against Humanity judge. Your task is to pick the funniest combination.");
        sb.AppendLine($"Black card: \"{blackCard.Text}\"");
        sb.AppendLine();
        sb.AppendLine("White card combinations:");
        
        for (int i = 0; i < combinations.Count; i++)
        {
            var combo = string.Join(", ", combinations[i].Select(c => $"\"{c.Text}\""));
            sb.AppendLine($"{i}: {combo}");
        }
        
        sb.AppendLine();
        sb.AppendLine("Select the funniest combination. Respond with JSON in this exact format:");
        sb.AppendLine("{ \"selectedIndex\": 0, \"reasoning\": \"Your explanation of why this combination is funniest\" }");
        
        return sb.ToString();
    }

    private static string BuildSelectionPromptWithReasoning(BlackCard blackCard, List<WhiteCard> availableCards, int count)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"You are playing Cards Against Humanity. Pick {count} white cards to create the funniest answer to this black card:");
        sb.AppendLine($"Black card: \"{blackCard.Text}\"");
        sb.AppendLine();
        sb.AppendLine("Available white cards:");
        
        for (int i = 0; i < availableCards.Count; i++)
        {
            sb.AppendLine($"{i}: \"{availableCards[i].Text}\"");
        }
        
        sb.AppendLine();
        sb.AppendLine($"Select {count} cards that would make the funniest combination. Respond with JSON in this exact format:");
        sb.AppendLine($"{{ \"selectedCards\": [1, 5, 2], \"reasoning\": \"Your explanation of why these cards work best together\" }}");
        
        return sb.ToString();
    }

    private static string CleanAiResponse(string content)
    {
        // Remove markdown code block formatting that OpenAI sometimes adds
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
}