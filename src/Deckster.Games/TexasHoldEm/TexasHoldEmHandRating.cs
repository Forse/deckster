using Deckster.Core.Games.Common;

namespace Deckster.Games.TexasHoldEm;

public class TexasHoldEmHandRating
{
    private readonly List<List<int>> _possibleStraights =
    [
        [1, 2, 3, 4, 5],    // Ace-low straight (wheel)
        [2, 3, 4, 5, 6],
        [3, 4, 5, 6, 7],
        [4, 5, 6, 7, 8],
        [5, 6, 7, 8, 9],
        [6, 7, 8, 9, 10],
        [7, 8, 9, 10, 11],
        [8, 9, 10, 11, 12],
        [9, 10, 11, 12, 13],
        [10, 11, 12, 13, 1] // Ace-high straight (10-J-Q-K-A)
    ];

    /// <summary>
    /// Normalize Ace (rank 1) to 14 for hand evaluation (Aces are high in poker)
    /// </summary>
    private static int NormalizeRank(int rank) => rank == 1 ? 14 : rank;

    public int HandRating(List<Card> cards)
    {
        // Base hand type score (multiplied by large number to allow kicker comparison)
        const int BASE_MULTIPLIER = 100000000; // 8 zeros for up to 5 kickers (each 2 digits)

        int baseScore = 0;
        List<int> kickers = new List<int>();

        if (HasStraightFlush(cards))
        {
            baseScore = 15;
            kickers = GetStraightFlushHighCards(cards);
        }
        else if (HasFourEquals(cards))
        {
            baseScore = 14;
            kickers = GetFourOfAKindKickers(cards);
        }
        else if (HasFullHouse(cards))
        {
            baseScore = 13;
            kickers = GetFullHouseKickers(cards);
        }
        else if (HasFlush(cards))
        {
            baseScore = 12;
            kickers = GetFlushHighCards(cards);
        }
        else if (HasStraight(cards))
        {
            baseScore = 11;
            kickers = GetStraightHighCards(cards);
        }
        else if (HasThreeEquals(cards))
        {
            baseScore = 10;
            kickers = GetThreeOfAKindKickers(cards);
        }
        else if (HasTwoPairs(cards))
        {
            baseScore = 9;
            kickers = GetTwoPairKickers(cards);
        }
        else if (HasSinglePair(cards))
        {
            baseScore = 8;
            kickers = GetPairKickers(cards);
        }
        else
        {
            baseScore = 1;
            kickers = GetHighCardKickers(cards);
        }

        // Combine base score with kickers
        // Kickers use powers of 100 to allow 2 digits per kicker position
        // Power range: 100^3 to 100^0 ensures kickers fit within 8 digits (00000000 to 99999999)
        int kickerScore = 0;
        for (int i = 0; i < Math.Min(5, kickers.Count); i++)
        {
            kickerScore += kickers[i] * (int)Math.Pow(100, 3 - i);
        }

        return baseScore * BASE_MULTIPLIER + kickerScore;
    }

    private List<int> GetFourOfAKindKickers(List<Card> cards)
    {
        var groups = cards.GroupBy(c => c.Rank).OrderByDescending(g => g.Count()).ThenByDescending(g => NormalizeRank(g.Key)).ToList();
        var result = new List<int>();
        result.Add(NormalizeRank(groups[0].Key)); // Four of a kind rank
        result.AddRange(groups.Skip(1).Select(g => NormalizeRank(g.Key))); // Remaining cards as kickers
        return result;
    }

    private List<int> GetFullHouseKickers(List<Card> cards)
    {
        var groups = cards.GroupBy(c => c.Rank).Where(g => g.Count() >= 2).OrderByDescending(g => g.Count()).ThenByDescending(g => NormalizeRank(g.Key)).ToList();
        var result = new List<int>();
        result.Add(NormalizeRank(groups[0].Key)); // Three of a kind rank
        result.Add(NormalizeRank(groups[1].Key)); // Pair rank
        return result;
    }

    private List<int> GetThreeOfAKindKickers(List<Card> cards)
    {
        var groups = cards.GroupBy(c => c.Rank).OrderByDescending(g => g.Count()).ThenByDescending(g => NormalizeRank(g.Key)).ToList();
        var result = new List<int>();
        result.Add(NormalizeRank(groups[0].Key)); // Three of a kind rank
        result.AddRange(groups.Skip(1).Select(g => NormalizeRank(g.Key)).Take(2)); // Top 2 kickers
        return result;
    }

    private List<int> GetTwoPairKickers(List<Card> cards)
    {
        var pairs = cards.GroupBy(c => c.Rank).Where(g => g.Count() >= 2).OrderByDescending(g => NormalizeRank(g.Key)).ToList();
        var nonPairs = cards.GroupBy(c => c.Rank).Where(g => g.Count() == 1).OrderByDescending(g => NormalizeRank(g.Key)).ToList();
        var result = new List<int>();
        result.Add(NormalizeRank(pairs[0].Key)); // Highest pair
        result.Add(NormalizeRank(pairs[1].Key)); // Second highest pair
        if (nonPairs.Any())
            result.Add(NormalizeRank(nonPairs[0].Key)); // Kicker
        return result;
    }

    private List<int> GetPairKickers(List<Card> cards)
    {
        var pair = cards.GroupBy(c => c.Rank).Where(g => g.Count() == 2).OrderByDescending(g => NormalizeRank(g.Key)).First();
        var kickers = cards.Where(c => c.Rank != pair.Key).OrderByDescending(c => NormalizeRank(c.Rank)).Take(3).Select(c => NormalizeRank(c.Rank)).ToList();
        var result = new List<int> { NormalizeRank(pair.Key) };
        result.AddRange(kickers);
        return result;
    }

    private List<int> GetHighCardKickers(List<Card> cards)
    {
        return cards.OrderByDescending(c => NormalizeRank(c.Rank)).Take(5).Select(c => NormalizeRank(c.Rank)).ToList();
    }

    private List<int> GetFlushHighCards(List<Card> cards)
    {
        var flushSuit = cards.GroupBy(c => c.Suit).First(g => g.Count() >= 5).Key;
        return cards.Where(c => c.Suit == flushSuit).OrderByDescending(c => NormalizeRank(c.Rank)).Take(5).Select(c => NormalizeRank(c.Rank)).ToList();
    }

    private List<int> GetStraightFlushHighCards(List<Card> cards)
    {
        // Find the suit that has the straight flush
        var cardsBySuit = cards.GroupBy(c => c.Suit);

        foreach (var suitGroup in cardsBySuit)
        {
            if (suitGroup.Count() >= 5)
            {
                var cardsInSuit = suitGroup.ToList();
                if (HasStraight(cardsInSuit))
                {
                    // Return the high card of this straight
                    return GetStraightHighCards(cardsInSuit);
                }
            }
        }

        return new List<int> { 0 };
    }

    private List<int> GetStraightHighCards(List<Card> cards)
    {
        var distinctRanks = cards.Select(i => i.Rank).Distinct().ToHashSet();

        // Find the highest straight
        foreach (var possibleStraight in _possibleStraights.AsEnumerable().Reverse())
        {
            if (possibleStraight.All(rank => distinctRanks.Contains(rank)))
            {
                // For Ace-low straight, the high card is 5
                if (possibleStraight.SequenceEqual(new[] { 1, 2, 3, 4, 5 }))
                    return new List<int> { 5 };
                // For Ace-high straight, the high card is Ace (1 but treated as 14)
                if (possibleStraight.SequenceEqual(new[] { 10, 11, 12, 13, 1 }))
                    return new List<int> { 14 }; // Ace-high
                // For other straights, return the highest rank
                return new List<int> { possibleStraight.Max() };
            }
        }

        return new List<int> { 0 };
    }

    public bool HasStraightFlush(List<Card> cards)
    {
        // A straight flush requires 5 cards of the same suit that form a straight
        // We need to check each suit separately
        var cardsBySuit = cards.GroupBy(c => c.Suit);

        foreach (var suitGroup in cardsBySuit)
        {
            // Need at least 5 cards of the same suit
            if (suitGroup.Count() >= 5)
            {
                var cardsInSuit = suitGroup.ToList();
                // Check if these cards of the same suit form a straight
                if (HasStraight(cardsInSuit))
                {
                    return true;
                }
            }
        }

        return false;
    }

    public bool HasFullHouse(List<Card> cards)
    {
        return (HasSinglePair(cards) || HasTwoPairs(cards)) && HasThreeEquals(cards);
    }

    public bool HasStraight(List<Card> cards)
    {
        var distinctRanks = cards.Select(i => i.Rank).Distinct().ToHashSet();

        // Check each possible straight pattern
        foreach (var possibleStraight in _possibleStraights)
        {
            if (possibleStraight.All(rank => distinctRanks.Contains(rank)))
            {
                return true;
            }
        }

        return false;
    }

    public bool HasFlush(List<Card> cards)
    {
        var suits = cards.GroupBy(i => i.Suit).ToList();
        return suits.Any(i => i.Count() >= 5);
    }

    public bool HasFourEquals(List<Card> cards)
    {
        var groups = cards.GroupBy(i => i.Rank).ToList();
        var pairs = groups.Where(g => g.Count() == 4);
        return pairs.Count() == 1;
    }

    public bool HasThreeEquals(List<Card> cards)
    {
        var groups = cards.GroupBy(i => i.Rank).ToList();
        var threeEquals = groups.Where(g => g.Count() == 3);
        return threeEquals.Any();
    }

    public bool HasTwoPairs(List<Card> cards)
    {
        var groups = cards.GroupBy(i => i.Rank).ToList();
        var pairs = groups.Where(g => g.Count() == 2);
        return pairs.Count() >= 2;
    }

    public bool HasSinglePair(List<Card> cards)
    {
        var groups = cards.GroupBy(i => i.Rank).ToList();
        var pairs = groups.Where(g => g.Count() == 2);
        return pairs.Count() == 1;
    }

    public Card HighCard(List<Card> cards)
    {
        return cards.MaxBy(i => NormalizeRank(i.Rank));
    }

    public string GetHandDescription(List<Card> cards)
    {
        if (HasStraightFlush(cards))
        {
            return "Straight Flush";
        }

        if (HasFourEquals(cards))
        {
            return "Four of a Kind";
        }

        if (HasFullHouse(cards))
        {
            return "Full House";
        }

        if (HasFlush(cards))
        {
            return "Flush";
        }

        if (HasStraight(cards))
        {
            return "Straight";
        }

        if (HasThreeEquals(cards))
        {
            return "Three of a Kind";
        }

        if (HasTwoPairs(cards))
        {
            return "Two Pair";
        }

        if (HasSinglePair(cards))
        {
            return "Pair";
        }

        var highCard = HighCard(cards);
        return $"High Card {GetRankName(highCard.Rank)}";
    }

    private static string GetRankName(int rank) => rank switch
    {
        1 => "Ace",
        11 => "Jack",
        12 => "Queen",
        13 => "King",
        _ => rank.ToString()
    };
}