using Deckster.Core.Games.Common;
using Deckster.Core.Games.TexasHoldEm;
using System.Text;

namespace Deckster.Server.AI;

/// <summary>
/// Pure LLM AI that relies entirely on language model for poker decisions
/// No traditional poker AI - all decisions come from the LLM
/// </summary>
public class PureLLMPokerAI
{
    private readonly IOllamaService _ollamaService;
    private readonly ILogger<PureLLMPokerAI> _logger;
    private readonly string _botName;
    private readonly string _personality;

    // Cache LLM decisions to avoid repeated calls for same situation
    private readonly Dictionary<string, (PokerDecision decision, DateTime timestamp)> _decisionCache = new();
    private const int CacheDurationSeconds = 30;

    public PureLLMPokerAI(
        IOllamaService ollamaService,
        ILogger<PureLLMPokerAI> logger,
        string botName,
        string personality)
    {
        _ollamaService = ollamaService;
        _logger = logger;
        _botName = botName;
        _personality = personality;
    }

    /// <summary>
    /// Make a decision using only the LLM
    /// </summary>
    public async Task<PokerDecision> MakeDecisionAsync(PlayerViewOfGame view, CancellationToken cancellationToken = default)
    {
        try
        {
            var cacheKey = GenerateCacheKey(view);

            // Check cache
            if (_decisionCache.TryGetValue(cacheKey, out var cached))
            {
                if ((DateTime.UtcNow - cached.timestamp).TotalSeconds < CacheDurationSeconds)
                {
                    _logger.LogDebug("{BotName}: Using cached LLM decision", _botName);
                    return cached.decision;
                }
            }

            // Build prompt
            var prompt = BuildPrompt(view);
            _logger.LogInformation("{BotName}: prompt {prompt}", _botName, prompt);

            // Call LLM
            var response = await _ollamaService.GenerateAsync(prompt, "llama3.2:3b", cancellationToken);

            _logger.LogInformation("{BotName}: response {response}", _botName, response);
            if (string.IsNullOrWhiteSpace(response))
            {
                _logger.LogWarning("{BotName}: LLM returned empty response, defaulting to CHECK/FOLD", _botName);
                return GetSafeDefault(view);
            }

            // Parse decision
            var decision = ParseLLMDecision(response, view);

            // Cache decision
            _decisionCache[cacheKey] = (decision, DateTime.UtcNow);

            _logger.LogInformation("{BotName}: LLM decided to {Action}" +
                (decision.Amount > 0 ? " ${Amount}" : ""),
                _botName, decision.Action, decision.Amount);

            return decision;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{BotName}: Error consulting LLM, using safe default", _botName);
            return GetSafeDefault(view);
        }
    }

    private string BuildPrompt(PlayerViewOfGame view)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"You are {_botName}, a poker player with this personality: {_personality}");
        sb.AppendLine();
        sb.AppendLine("=== CURRENT SITUATION ===");
        sb.AppendLine($"Your hole cards: {FormatCards(view.Cards)}");
        sb.AppendLine($"Community cards: {FormatCards(view.CardsOnTable)}");
        sb.AppendLine($"Your stack: ${view.StackSize}");
        sb.AppendLine($"Your current bet this round: ${view.CurrentBet}");
        sb.AppendLine($"Total pot: ${view.PotSize}");
        sb.AppendLine($"Big blind: ${view.BigBlind}");

        var activePlayers = view.OtherPlayers.Count(p => !p.HasFolded);
        sb.AppendLine($"Opponents still in hand: {activePlayers}");

        var maxBet = view.OtherPlayers.Any() ? view.OtherPlayers.Max(p => p.CurrentBet) : 0;
        var callCost = Math.Max(0, maxBet - view.CurrentBet);

        if (callCost > 0)
        {
            sb.AppendLine($"Cost to call: ${callCost}");
            sb.AppendLine($"Pot odds: {view.PotSize}:{callCost} ({(double)view.PotSize / callCost:F1} to 1)");
        }
        else
        {
            sb.AppendLine("You can check (no cost to stay in)");
        }

        sb.AppendLine();
        sb.AppendLine("=== YOUR OPTIONS ===");
        if (callCost > 0)
        {
            sb.AppendLine("1. FOLD - Give up your hand");
            sb.AppendLine($"2. CALL - Match the bet (${callCost})");
            sb.AppendLine($"3. RAISE - Increase the bet (suggest amount based on pot/hand)");
        }
        else
        {
            sb.AppendLine("1. CHECK - Stay in without betting");
            sb.AppendLine("2. BET - Make a bet (suggest amount based on pot/hand)");
        }

        sb.AppendLine();
        sb.AppendLine("=== YOUR DECISION ===");
        sb.AppendLine("Respond with ONE of these actions and optionally an amount:");
        sb.AppendLine("- FOLD");
        sb.AppendLine("- CHECK");
        sb.AppendLine("- CALL");
        sb.AppendLine("- BET <amount> or RAISE <amount> (example: BET 100)");
        sb.AppendLine();
        sb.AppendLine("Think about: hand strength, pot odds, opponent behavior, position, your personality.");
        sb.AppendLine("Your response (action only or action with amount):");

        return sb.ToString();
    }

    private string FormatCards(List<Card> cards)
    {
        if (!cards.Any()) return "none yet";
        return string.Join(", ", cards.Select(c => $"{FormatRank(c.Rank)}{FormatSuit(c.Suit)}"));
    }

    private string FormatRank(int rank) => rank switch
    {
        1 => "A",
        11 => "J",
        12 => "Q",
        13 => "K",
        _ => rank.ToString()
    };

    private string FormatSuit(Suit suit) => suit switch
    {
        Suit.Hearts => "♥",
        Suit.Diamonds => "♦",
        Suit.Clubs => "♣",
        Suit.Spades => "♠",
        _ => suit.ToString()[0].ToString()
    };

    private string GenerateCacheKey(PlayerViewOfGame view)
    {
        return $"{string.Join(",", view.Cards.Select(c => $"{c.Rank}{c.Suit}"))}" +
               $"_{string.Join(",", view.CardsOnTable.Select(c => $"{c.Rank}{c.Suit}"))}" +
               $"_{view.CurrentBet}_{view.PotSize}";
    }

    private PokerDecision ParseLLMDecision(string response, PlayerViewOfGame view)
    {
        var text = response.Trim().ToUpperInvariant();

        // Extract bet/raise amounts - handle with or without $ sign
        var betMatch = System.Text.RegularExpressions.Regex.Match(text, @"(BET|RAISE)\s+\$?(\d+)");

        if (text.Contains("FOLD"))
        {
            return new PokerDecision { Action = PokerAction.Fold };
        }

        if (text.Contains("CHECK"))
        {
            return new PokerDecision { Action = PokerAction.Check };
        }

        if (text.Contains("CALL"))
        {
            return new PokerDecision { Action = PokerAction.Call };
        }

        if (text.Contains("BET") || text.Contains("RAISE"))
        {
            int betAmount;

            if (betMatch.Success && int.TryParse(betMatch.Groups[2].Value, out betAmount))
            {
                // Use LLM suggested amount
                betAmount = Math.Min(betAmount, view.StackSize);
            }
            else
            {
                // LLM didn't specify amount, use pot-based sizing
                var maxBet = view.OtherPlayers.Any() ? view.OtherPlayers.Max(p => p.CurrentBet) : 0;
                var callCost = Math.Max(0, maxBet - view.CurrentBet);

                // Default to half pot bet/raise
                betAmount = callCost + (view.PotSize / 2);
                betAmount = Math.Min(betAmount, view.StackSize);

                _logger.LogDebug("{BotName}: LLM didn't specify amount, using half pot: ${Amount}",
                    _botName, betAmount);
            }

            return new PokerDecision { Action = PokerAction.Bet, Amount = betAmount };
        }

        // Default: play safe
        _logger.LogWarning("{BotName}: Could not parse LLM response: '{Response}', using safe default",
            _botName, response);
        return GetSafeDefault(view);
    }

    private PokerDecision GetSafeDefault(PlayerViewOfGame view)
    {
        var maxBet = view.OtherPlayers.Any() ? view.OtherPlayers.Max(p => p.CurrentBet) : 0;
        var callCost = Math.Max(0, maxBet - view.CurrentBet);

        if (callCost == 0)
        {
            return new PokerDecision { Action = PokerAction.Check };
        }
        else
        {
            return new PokerDecision { Action = PokerAction.Fold };
        }
    }
}
