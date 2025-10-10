using Deckster.Core.Games.Common;
using Deckster.Core.Games.TexasHoldEm;
using Deckster.Games.TexasHoldEm;

namespace Deckster.Server.AI;

/// <summary>
/// Play style personality for poker bots
/// </summary>
public enum PlayStyle
{
    TightPassive,      // "The Rock" - only plays premium hands, rarely bets
    TightAggressive,   // "The Shark" - selective but aggressive when playing
    LoosePassive,      // "The Fish" - plays many hands, calls often
    LooseAggressive,   // "The Maniac" - plays everything aggressively
    Balanced           // Balanced strategy
}

/// <summary>
/// Traditional poker AI that evaluates hands and makes strategic decisions
/// </summary>
public class PokerStrategy
{
    private readonly PlayStyle _playStyle;
    private readonly Random _random = new();
    private readonly TexasHoldEmHandRating _handRating = new();

    // Personality parameters
    private readonly double _tightness;    // 0.0 = loose (plays many hands), 1.0 = tight (plays few hands)
    private readonly double _aggression;   // 0.0 = passive (checks/calls), 1.0 = aggressive (bets/raises)
    private readonly double _bluffFrequency; // 0.0 = never bluffs, 1.0 = always bluffs

    public PokerStrategy(PlayStyle playStyle)
    {
        _playStyle = playStyle;

        // Configure personality parameters based on play style
        (_tightness, _aggression, _bluffFrequency) = playStyle switch
        {
            PlayStyle.TightPassive => (0.8, 0.2, 0.05),
            PlayStyle.TightAggressive => (0.7, 0.8, 0.15),
            PlayStyle.LoosePassive => (0.3, 0.2, 0.1),
            PlayStyle.LooseAggressive => (0.3, 0.9, 0.3),
            PlayStyle.Balanced => (0.5, 0.5, 0.1),
            _ => (0.5, 0.5, 0.1)
        };
    }

    /// <summary>
    /// Evaluate hand strength on a scale of 0.0 to 1.0
    /// Uses a simplified approach based on hand ranking
    /// </summary>
    public double EvaluateHandStrength(List<Card> holeCards, List<Card> communityCards)
    {
        var allCards = holeCards.Concat(communityCards).ToList();

        if (allCards.Count < 2)
            return 0.0;

        var score = _handRating.HandRating(allCards);

        // Normalize score to 0.0-1.0 range
        // Base scores: 1 (high card) to 15 (straight flush)
        // Each multiplied by 100000000
        var baseScore = score / 100000000;

        // Map base score to hand strength
        return baseScore switch
        {
            >= 15 => 1.0,     // Straight Flush
            >= 14 => 0.95,    // Four of a Kind
            >= 13 => 0.90,    // Full House
            >= 12 => 0.85,    // Flush
            >= 11 => 0.80,    // Straight
            >= 10 => 0.70,    // Three of a Kind
            >= 9 => 0.60,     // Two Pair
            >= 8 => 0.50,     // Pair
            _ => EvaluateHighCardStrength(holeCards, communityCards) // High card
        };
    }

    private double EvaluateHighCardStrength(List<Card> holeCards, List<Card> communityCards)
    {
        // Pre-flop hand strength evaluation
        if (communityCards.Count == 0)
        {
            return EvaluatePreFlopStrength(holeCards);
        }

        // Post-flop: high card is weak
        return 0.2;
    }

    private double EvaluatePreFlopStrength(List<Card> holeCards)
    {
        if (holeCards.Count < 2)
            return 0.0;

        var card1 = holeCards[0];
        var card2 = holeCards[1];

        var isPair = card1.Rank == card2.Rank;
        var isSuited = card1.Suit == card2.Suit;
        var highCard = Math.Max(card1.Rank, card2.Rank);
        var lowCard = Math.Min(card1.Rank, card2.Rank);
        var gap = Math.Abs(card1.Rank - card2.Rank);

        // Premium hands
        if (isPair && highCard >= 10) return 0.9;  // TT+
        if (isPair && highCard >= 7) return 0.7;   // 77-99
        if (highCard == 1 && lowCard >= 10) return 0.85; // AK, AQ, AJ
        if (highCard >= 11 && lowCard >= 10) return 0.75; // KQ, KJ, QJ

        // Good hands
        if (isPair) return 0.55; // Small pairs
        if (isSuited && gap <= 2 && highCard >= 10) return 0.65; // Suited connectors with high cards
        if (highCard == 1) return 0.6; // Any ace

        // Mediocre hands
        if (isSuited && gap <= 3) return 0.45; // Suited connectors
        if (highCard >= 10) return 0.40; // High cards

        // Weak hands
        return 0.25;
    }

    /// <summary>
    /// Decide whether to play this hand based on hand strength and play style
    /// </summary>
    public bool ShouldPlayHand(double handStrength)
    {
        // Adjust threshold based on tightness
        var threshold = 0.3 + (_tightness * 0.4); // Range: 0.3 to 0.7
        return handStrength >= threshold || _random.NextDouble() < (1 - _tightness) * 0.2;
    }

    /// <summary>
    /// Decide whether to bet/raise based on hand strength and aggression
    /// </summary>
    public bool ShouldBet(double handStrength, double potOdds)
    {
        // Bluff sometimes
        if (_random.NextDouble() < _bluffFrequency && handStrength > 0.3)
            return true;

        // Bet with good hands
        var betThreshold = 0.5 + (0.3 * (1 - _aggression));
        return handStrength >= betThreshold;
    }

    /// <summary>
    /// Calculate appropriate bet size based on hand strength and pot size
    /// </summary>
    public int CalculateBetSize(double handStrength, int potSize, int stackSize)
    {
        // Calculate bet as percentage of pot
        var betPercentage = handStrength switch
        {
            >= 0.9 => 0.8 + (_aggression * 0.4),  // 80-120% pot with great hands
            >= 0.7 => 0.5 + (_aggression * 0.3),  // 50-80% pot with good hands
            >= 0.5 => 0.3 + (_aggression * 0.2),  // 30-50% pot with okay hands
            _ => 0.2 + (_aggression * 0.1)        // 20-30% pot with weak hands (bluff)
        };

        var betSize = (int)(potSize * betPercentage);

        // Add some randomness (-20% to +20%)
        betSize = (int)(betSize * (0.8 + _random.NextDouble() * 0.4));

        // Ensure minimum bet and don't exceed stack
        betSize = Math.Max(2, Math.Min(betSize, stackSize));

        return betSize;
    }

    /// <summary>
    /// Calculate pot odds: pot size / cost to call
    /// </summary>
    public double CalculatePotOdds(int potSize, int callCost)
    {
        if (callCost == 0) return double.MaxValue;
        return (double)potSize / callCost;
    }

    public PlayStyle GetPlayStyle() => _playStyle;
}
