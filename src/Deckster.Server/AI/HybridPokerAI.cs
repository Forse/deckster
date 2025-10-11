using Deckster.Core.Games.Common;
using Deckster.Core.Games.TexasHoldEm;
using System.Text;

namespace Deckster.Server.AI;

/// <summary>
/// Hybrid AI that uses LLM for strategic reasoning and traditional AI for execution
/// </summary>
public class HybridPokerAI
{
    private readonly IOllamaService _ollamaService;
    private readonly PokerStrategy _strategy;
    private readonly ILogger<HybridPokerAI> _logger;
    private readonly string _botName;
    private readonly bool _useLLM;

    // Cache LLM decisions to avoid repeated calls
    private readonly Dictionary<string, (string decision, DateTime timestamp)> _decisionCache = new();
    private const int CacheDurationSeconds = 60;

    public HybridPokerAI(
        IOllamaService ollamaService,
        PokerStrategy strategy,
        ILogger<HybridPokerAI> logger,
        string botName,
        bool useLLM = true)
    {
        _ollamaService = ollamaService;
        _strategy = strategy;
        _logger = logger;
        _botName = botName;
        _useLLM = useLLM;
    }

    /// <summary>
    /// Make a decision using hybrid approach:
    /// 1. Traditional AI evaluates hand and suggests action
    /// 2. LLM reviews decision and may override based on broader strategy
    /// 3. Return final decision
    /// </summary>
    public async Task<PokerDecision> MakeDecisionAsync(PlayerViewOfGame view, CancellationToken cancellationToken = default)
    {
        // Step 1: Traditional AI makes initial decision
        var traditionalDecision = MakeTraditionalDecision(view);

        // Step 2: If LLM is enabled and available, consult it for strategic override
        if (_useLLM)
        {
            var llmOverride = await ConsultLLMAsync(view, traditionalDecision, cancellationToken);
            if (llmOverride != null)
            {
                _logger.LogInformation("{BotName}: LLM overrode {TraditionalAction} with {LLMAction}",
                    _botName, traditionalDecision.Action, llmOverride.Action);
                return llmOverride;
            }
        }

        return traditionalDecision;
    }

    private PokerDecision MakeTraditionalDecision(PlayerViewOfGame view)
    {
        var handStrength = _strategy.EvaluateHandStrength(view.Cards, view.CardsOnTable);
        var maxBet = view.OtherPlayers.Any() ? view.OtherPlayers.Max(p => p.CurrentBet) : 0;
        var callCost = Math.Max(0, maxBet - view.CurrentBet);
        var potSize = view.PotSize;
        var potOdds = _strategy.CalculatePotOdds(potSize, callCost);

        _logger.LogDebug("{BotName}: Hand strength: {Strength:F2}, Pot odds: {PotOdds:F2}, Call cost: {CallCost}",
            _botName, handStrength, potOdds, callCost);

        // Decision logic
        if (!_strategy.ShouldPlayHand(handStrength))
        {
            if (callCost == 0)
                return new PokerDecision { Action = PokerAction.Check };
            return new PokerDecision { Action = PokerAction.Fold };
        }

        // We want to play this hand
        if (callCost == 0)
        {
            // No cost to stay in - check or bet
            if (_strategy.ShouldBet(handStrength, potOdds))
            {
                var betSize = _strategy.CalculateBetSize(handStrength, potSize, view.StackSize);
                return new PokerDecision { Action = PokerAction.Bet, Amount = betSize };
            }
            return new PokerDecision { Action = PokerAction.Check };
        }

        // There's a cost to call
        if (_strategy.ShouldBet(handStrength, potOdds) && handStrength > 0.65)
        {
            // Raise
            var raiseAmount = callCost + _strategy.CalculateBetSize(handStrength, potSize, view.StackSize - callCost);
            return new PokerDecision { Action = PokerAction.Bet, Amount = raiseAmount };
        }

        // Just call
        return new PokerDecision { Action = PokerAction.Call };
    }

    private async Task<PokerDecision?> ConsultLLMAsync(PlayerViewOfGame view, PokerDecision traditionalDecision, CancellationToken cancellationToken)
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
                    return ParseLLMDecision(cached.decision, view);
                }
            }

            // Build prompt
            var prompt = BuildPrompt(view, traditionalDecision);

            _logger.LogInformation("{BotName}: prompt {Prompt}", _botName, prompt);

            // Call LLM
            var response = await _ollamaService.GenerateAsync(prompt, "llama3.2:3b", cancellationToken);

            _logger.LogInformation("{BotName}: response {Response}", _botName, response);

            if (string.IsNullOrWhiteSpace(response))
            {
                _logger.LogDebug("{BotName}: LLM unavailable, using traditional decision", _botName);
                return null;
            }

            // Cache response
            _decisionCache[cacheKey] = (response, DateTime.UtcNow);

            // Parse and return
            return ParseLLMDecision(response, view);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "{BotName}: Error consulting LLM, falling back to traditional AI", _botName);
            return null;
        }
    }

    private string BuildPrompt(PlayerViewOfGame view, PokerDecision traditionalDecision)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"You are {_botName}, a {_strategy.GetPlayStyle()} poker player.");
        sb.AppendLine();
        sb.AppendLine("Current situation:");
        sb.AppendLine($"- Your hole cards: {FormatCards(view.Cards)}");
        sb.AppendLine($"- Community cards: {FormatCards(view.CardsOnTable)}");
        sb.AppendLine($"- Your stack: ${view.StackSize}");
        sb.AppendLine($"- Current bet: ${view.CurrentBet}");
        sb.AppendLine($"- Pot size: ${view.PotSize}");
        sb.AppendLine($"- Opponents still in: {view.OtherPlayers.Count(p => !p.HasFolded)}");

        var maxBet = view.OtherPlayers.Any() ? view.OtherPlayers.Max(p => p.CurrentBet) : 0;
        var callCost = Math.Max(0, maxBet - view.CurrentBet);
        if (callCost > 0)
        {
            sb.AppendLine($"- Cost to call: ${callCost}");
        }

        sb.AppendLine();
        sb.AppendLine($"Traditional AI suggests: {traditionalDecision.Action}" +
            (traditionalDecision.Amount > 0 ? $" ${traditionalDecision.Amount}" : ""));
        sb.AppendLine();
        sb.AppendLine("Should you follow this advice? Reply with ONLY one word:");
        sb.AppendLine("- AGREE (follow the suggestion)");
        sb.AppendLine("- FOLD (fold your hand)");
        sb.AppendLine("- CHECK (check if possible)");
        sb.AppendLine("- CALL (call the bet)");
        sb.AppendLine("- BET (bet or raise)");
        sb.AppendLine();
        sb.AppendLine("Your response (one word only):");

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
        // Create a simple cache key based on game state
        return $"{string.Join(",", view.Cards.Select(c => $"{c.Rank}{c.Suit}"))}" +
               $"_{string.Join(",", view.CardsOnTable.Select(c => $"{c.Rank}{c.Suit}"))}" +
               $"_{view.CurrentBet}_{view.PotSize}";
    }

    private PokerDecision? ParseLLMDecision(string response, PlayerViewOfGame view)
    {
        // Extract action from LLM response (it should be one of: AGREE, FOLD, CHECK, CALL, BET)
        var action = response.Trim().ToUpperInvariant();

        if (action.Contains("AGREE"))
            return null; // Use traditional decision

        if (action.Contains("FOLD"))
            return new PokerDecision { Action = PokerAction.Fold };

        if (action.Contains("CHECK"))
            return new PokerDecision { Action = PokerAction.Check };

        if (action.Contains("CALL"))
            return new PokerDecision { Action = PokerAction.Call };

        if (action.Contains("BET") || action.Contains("RAISE"))
        {
            // Use traditional AI to calculate bet size
            var handStrength = _strategy.EvaluateHandStrength(view.Cards, view.CardsOnTable);
            var betSize = _strategy.CalculateBetSize(handStrength, view.PotSize, view.StackSize);
            return new PokerDecision { Action = PokerAction.Bet, Amount = betSize };
        }

        // Default: use traditional decision
        return null;
    }
}

public enum PokerAction
{
    Fold,
    Check,
    Call,
    Bet
}

public class PokerDecision
{
    public PokerAction Action { get; set; }
    public int Amount { get; set; }
}
