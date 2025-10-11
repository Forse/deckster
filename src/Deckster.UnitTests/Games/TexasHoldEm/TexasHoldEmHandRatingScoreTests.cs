using Deckster.Core.Games.Common;
using Deckster.Games.TexasHoldEm;
using NUnit.Framework;

namespace Deckster.UnitTests.Games.TexasHoldEm;

/// <summary>
/// Comprehensive tests for hand scoring to ensure correct ranking order
/// </summary>
public class TexasHoldEmHandRatingScoreTests
{
    private TexasHoldEmHandRating _rating = null!;

    [SetUp]
    public void Setup()
    {
        _rating = new TexasHoldEmHandRating();
    }

    #region Basic Hand Type Ranking Tests

    [Test]
    public void StraightFlush_ShouldBeatFourOfAKind()
    {
        // Straight flush: 5-high (worst possible)
        var straightFlush = new List<Card>
        {
            new Card(1, Suit.Diamonds),  // Ace (acts as 1 in wheel)
            new Card(2, Suit.Diamonds),
            new Card(3, Suit.Diamonds),
            new Card(4, Suit.Diamonds),
            new Card(5, Suit.Diamonds),
        };

        // Four Aces (best possible four of a kind)
        var fourOfAKind = new List<Card>
        {
            new Card(1, Suit.Diamonds),
            new Card(1, Suit.Clubs),
            new Card(1, Suit.Hearts),
            new Card(1, Suit.Spades),
            new Card(13, Suit.Diamonds), // King kicker
        };

        var straightFlushScore = _rating.HandRating(straightFlush);
        var fourOfAKindScore = _rating.HandRating(fourOfAKind);

        Assert.That(straightFlushScore, Is.GreaterThan(fourOfAKindScore),
            $"Straight Flush ({straightFlushScore}) should beat Four of a Kind ({fourOfAKindScore})");
    }

    [Test]
    public void FourOfAKind_ShouldBeatFullHouse()
    {
        // Four 2s (worst possible four of a kind)
        var fourOfAKind = new List<Card>
        {
            new Card(2, Suit.Diamonds),
            new Card(2, Suit.Clubs),
            new Card(2, Suit.Hearts),
            new Card(2, Suit.Spades),
            new Card(3, Suit.Diamonds),
        };

        // Aces full of Kings (best possible full house)
        var fullHouse = new List<Card>
        {
            new Card(1, Suit.Diamonds),
            new Card(1, Suit.Clubs),
            new Card(1, Suit.Hearts),
            new Card(13, Suit.Spades),
            new Card(13, Suit.Diamonds),
        };

        var fourOfAKindScore = _rating.HandRating(fourOfAKind);
        var fullHouseScore = _rating.HandRating(fullHouse);

        Assert.That(fourOfAKindScore, Is.GreaterThan(fullHouseScore),
            $"Four of a Kind ({fourOfAKindScore}) should beat Full House ({fullHouseScore})");
    }

    [Test]
    public void FullHouse_ShouldBeatFlush()
    {
        // 2s full of 3s (worst possible full house)
        var fullHouse = new List<Card>
        {
            new Card(2, Suit.Diamonds),
            new Card(2, Suit.Clubs),
            new Card(2, Suit.Hearts),
            new Card(3, Suit.Spades),
            new Card(3, Suit.Diamonds),
        };

        // Ace-high flush (NOT a straight - skips the 9)
        var flush = new List<Card>
        {
            new Card(1, Suit.Diamonds),  // Ace
            new Card(13, Suit.Diamonds), // King
            new Card(12, Suit.Diamonds), // Queen
            new Card(11, Suit.Diamonds), // Jack
            new Card(8, Suit.Diamonds),  // 8 (breaks the straight)
        };

        var fullHouseScore = _rating.HandRating(fullHouse);
        var flushScore = _rating.HandRating(flush);

        Assert.That(fullHouseScore, Is.GreaterThan(flushScore),
            $"Full House ({fullHouseScore}) should beat Flush ({flushScore})");
    }

    [Test]
    public void Flush_ShouldBeatStraight()
    {
        // 7-high flush (very weak flush)
        var flush = new List<Card>
        {
            new Card(7, Suit.Diamonds),
            new Card(5, Suit.Diamonds),
            new Card(4, Suit.Diamonds),
            new Card(3, Suit.Diamonds),
            new Card(2, Suit.Diamonds),
        };

        // Ace-high straight (best possible straight)
        var straight = new List<Card>
        {
            new Card(10, Suit.Diamonds),
            new Card(11, Suit.Clubs),
            new Card(12, Suit.Hearts),
            new Card(13, Suit.Spades),
            new Card(1, Suit.Diamonds), // Ace
        };

        var flushScore = _rating.HandRating(flush);
        var straightScore = _rating.HandRating(straight);

        Assert.That(flushScore, Is.GreaterThan(straightScore),
            $"Flush ({flushScore}) should beat Straight ({straightScore})");
    }

    [Test]
    public void Straight_ShouldBeatThreeOfAKind()
    {
        // 5-high straight (wheel - worst possible straight)
        var straight = new List<Card>
        {
            new Card(1, Suit.Diamonds),  // Ace (acts as 1)
            new Card(2, Suit.Clubs),
            new Card(3, Suit.Hearts),
            new Card(4, Suit.Spades),
            new Card(5, Suit.Diamonds),
        };

        // Three Aces (best possible three of a kind)
        var threeOfAKind = new List<Card>
        {
            new Card(1, Suit.Diamonds),
            new Card(1, Suit.Clubs),
            new Card(1, Suit.Hearts),
            new Card(13, Suit.Spades),
            new Card(12, Suit.Diamonds),
        };

        var straightScore = _rating.HandRating(straight);
        var threeOfAKindScore = _rating.HandRating(threeOfAKind);

        Assert.That(straightScore, Is.GreaterThan(threeOfAKindScore),
            $"Straight ({straightScore}) should beat Three of a Kind ({threeOfAKindScore})");
    }

    [Test]
    public void ThreeOfAKind_ShouldBeatTwoPair()
    {
        // Three 2s (worst possible three of a kind)
        var threeOfAKind = new List<Card>
        {
            new Card(2, Suit.Diamonds),
            new Card(2, Suit.Clubs),
            new Card(2, Suit.Hearts),
            new Card(3, Suit.Spades),
            new Card(4, Suit.Diamonds),
        };

        // Aces and Kings (best possible two pair)
        var twoPair = new List<Card>
        {
            new Card(1, Suit.Diamonds),
            new Card(1, Suit.Clubs),
            new Card(13, Suit.Hearts),
            new Card(13, Suit.Spades),
            new Card(12, Suit.Diamonds),
        };

        var threeOfAKindScore = _rating.HandRating(threeOfAKind);
        var twoPairScore = _rating.HandRating(twoPair);

        Assert.That(threeOfAKindScore, Is.GreaterThan(twoPairScore),
            $"Three of a Kind ({threeOfAKindScore}) should beat Two Pair ({twoPairScore})");
    }

    [Test]
    public void TwoPair_ShouldBeatOnePair()
    {
        // 2s and 3s (worst possible two pair)
        var twoPair = new List<Card>
        {
            new Card(2, Suit.Diamonds),
            new Card(2, Suit.Clubs),
            new Card(3, Suit.Hearts),
            new Card(3, Suit.Spades),
            new Card(4, Suit.Diamonds),
        };

        // Pair of Aces (best possible pair)
        var onePair = new List<Card>
        {
            new Card(1, Suit.Diamonds),
            new Card(1, Suit.Clubs),
            new Card(13, Suit.Hearts),
            new Card(12, Suit.Spades),
            new Card(11, Suit.Diamonds),
        };

        var twoPairScore = _rating.HandRating(twoPair);
        var onePairScore = _rating.HandRating(onePair);

        Assert.That(twoPairScore, Is.GreaterThan(onePairScore),
            $"Two Pair ({twoPairScore}) should beat One Pair ({twoPairScore})");
    }

    [Test]
    public void OnePair_ShouldBeatHighCard()
    {
        // Pair of 2s (worst possible pair)
        var onePair = new List<Card>
        {
            new Card(2, Suit.Diamonds),
            new Card(2, Suit.Clubs),
            new Card(3, Suit.Hearts),
            new Card(4, Suit.Spades),
            new Card(5, Suit.Diamonds),
        };

        // Ace high (best possible high card)
        var highCard = new List<Card>
        {
            new Card(1, Suit.Diamonds),
            new Card(13, Suit.Clubs),
            new Card(12, Suit.Hearts),
            new Card(11, Suit.Spades),
            new Card(9, Suit.Diamonds),
        };

        var onePairScore = _rating.HandRating(onePair);
        var highCardScore = _rating.HandRating(highCard);

        Assert.That(onePairScore, Is.GreaterThan(highCardScore),
            $"One Pair ({onePairScore}) should beat High Card ({highCardScore})");
    }

    #endregion

    #region Edge Cases

    [Test]
    public void FlushAndStraight_ButNotStraightFlush_ShouldBeFlush()
    {
        // This is the critical bug scenario from the user's report
        // You have BOTH a straight AND a flush, but they're NOT the same 5 cards
        // Community: A♦ K♦ Q♦ J♥ 10♥  (straight: A-K-Q-J-10, flush: needs one more diamond)
        // Player hole: 3♦ 4♦  (now have flush in diamonds: A♦ K♦ Q♦ 4♦ 3♦, but NOT a straight flush)
        var cards = new List<Card>
        {
            // Player's hole cards
            new Card(3, Suit.Diamonds),
            new Card(4, Suit.Diamonds),
            // Community cards
            new Card(1, Suit.Diamonds),  // Ace of Diamonds
            new Card(13, Suit.Diamonds), // King of Diamonds
            new Card(12, Suit.Diamonds), // Queen of Diamonds
            new Card(11, Suit.Hearts),   // Jack of Hearts
            new Card(10, Suit.Hearts),   // 10 of Hearts
        };

        // This hand has BOTH a straight (A-K-Q-J-10) and a flush (A♦ K♦ Q♦ 4♦ 3♦)
        // But it's NOT a straight flush!
        Assert.That(_rating.HasStraight(cards), Is.True, "Should have a straight");
        Assert.That(_rating.HasFlush(cards), Is.True, "Should have a flush");
        Assert.That(_rating.HasStraightFlush(cards), Is.False, "Should NOT be a straight flush");

        // The hand should be scored as a FLUSH, not a straight flush
        var score = _rating.HandRating(cards);
        var description = _rating.GetHandDescription(cards);

        Assert.That(description, Is.EqualTo("Flush"), "Hand description should be 'Flush'");

        // Score should start with 12 (flush), not 15 (straight flush)
        var baseScore = score / 100000000;
        Assert.That(baseScore, Is.EqualTo(12), $"Base score should be 12 (Flush), not {baseScore}");
    }

    [Test]
    public void ActualStraightFlush_ShouldBeDetected()
    {
        // This IS a straight flush - all 5 cards are diamonds AND form a straight
        var cards = new List<Card>
        {
            new Card(9, Suit.Diamonds),
            new Card(10, Suit.Diamonds),
            new Card(11, Suit.Diamonds),
            new Card(12, Suit.Diamonds),
            new Card(13, Suit.Diamonds),
            new Card(2, Suit.Clubs),  // Extra card
            new Card(3, Suit.Hearts), // Extra card
        };

        Assert.That(_rating.HasStraightFlush(cards), Is.True);
        var description = _rating.GetHandDescription(cards);
        Assert.That(description, Is.EqualTo("Straight Flush"));

        var score = _rating.HandRating(cards);
        var baseScore = score / 100000000;
        Assert.That(baseScore, Is.EqualTo(15), "Base score should be 15 (Straight Flush)");
    }

    #endregion

    #region Kicker Tests - Same Hand Type

    [Test]
    public void HigherFlush_ShouldBeatLowerFlush()
    {
        // Ace-high flush
        var higherFlush = new List<Card>
        {
            new Card(1, Suit.Diamonds),
            new Card(12, Suit.Diamonds),
            new Card(11, Suit.Diamonds),
            new Card(8, Suit.Diamonds),
            new Card(5, Suit.Diamonds),
        };

        // King-high flush
        var lowerFlush = new List<Card>
        {
            new Card(13, Suit.Clubs),
            new Card(12, Suit.Clubs),
            new Card(11, Suit.Clubs),
            new Card(8, Suit.Clubs),
            new Card(5, Suit.Clubs),
        };

        var higherScore = _rating.HandRating(higherFlush);
        var lowerScore = _rating.HandRating(lowerFlush);

        Assert.That(higherScore, Is.GreaterThan(lowerScore),
            $"Ace-high flush ({higherScore}) should beat King-high flush ({lowerScore})");
    }

    [Test]
    public void HigherTwoPair_ShouldBeatLowerTwoPair()
    {
        // Aces and Kings
        var higherTwoPair = new List<Card>
        {
            new Card(1, Suit.Diamonds),
            new Card(1, Suit.Clubs),
            new Card(13, Suit.Hearts),
            new Card(13, Suit.Spades),
            new Card(12, Suit.Diamonds),
        };

        // Aces and Queens
        var lowerTwoPair = new List<Card>
        {
            new Card(1, Suit.Diamonds),
            new Card(1, Suit.Clubs),
            new Card(12, Suit.Hearts),
            new Card(12, Suit.Spades),
            new Card(11, Suit.Diamonds),
        };

        var higherScore = _rating.HandRating(higherTwoPair);
        var lowerScore = _rating.HandRating(lowerTwoPair);

        Assert.That(higherScore, Is.GreaterThan(lowerScore),
            $"Aces and Kings ({higherScore}) should beat Aces and Queens ({lowerScore})");
    }

    #endregion

    #region Score Format Validation Tests

    [Test]
    public void AllHandTypes_ShouldHaveCorrectBaseScore()
    {
        var straightFlush = _rating.HandRating(new List<Card>
        {
            new Card(2, Suit.Diamonds),
            new Card(3, Suit.Diamonds),
            new Card(4, Suit.Diamonds),
            new Card(5, Suit.Diamonds),
            new Card(6, Suit.Diamonds),
        });

        var fourOfAKind = _rating.HandRating(new List<Card>
        {
            new Card(2, Suit.Diamonds),
            new Card(2, Suit.Clubs),
            new Card(2, Suit.Hearts),
            new Card(2, Suit.Spades),
            new Card(3, Suit.Diamonds),
        });

        var fullHouse = _rating.HandRating(new List<Card>
        {
            new Card(2, Suit.Diamonds),
            new Card(2, Suit.Clubs),
            new Card(2, Suit.Hearts),
            new Card(3, Suit.Spades),
            new Card(3, Suit.Diamonds),
        });

        var flush = _rating.HandRating(new List<Card>
        {
            new Card(2, Suit.Diamonds),
            new Card(4, Suit.Diamonds),
            new Card(6, Suit.Diamonds),
            new Card(8, Suit.Diamonds),
            new Card(10, Suit.Diamonds),
        });

        var straight = _rating.HandRating(new List<Card>
        {
            new Card(2, Suit.Diamonds),
            new Card(3, Suit.Clubs),
            new Card(4, Suit.Hearts),
            new Card(5, Suit.Spades),
            new Card(6, Suit.Diamonds),
        });

        var threeOfAKind = _rating.HandRating(new List<Card>
        {
            new Card(2, Suit.Diamonds),
            new Card(2, Suit.Clubs),
            new Card(2, Suit.Hearts),
            new Card(3, Suit.Spades),
            new Card(4, Suit.Diamonds),
        });

        var twoPair = _rating.HandRating(new List<Card>
        {
            new Card(2, Suit.Diamonds),
            new Card(2, Suit.Clubs),
            new Card(3, Suit.Hearts),
            new Card(3, Suit.Spades),
            new Card(4, Suit.Diamonds),
        });

        var onePair = _rating.HandRating(new List<Card>
        {
            new Card(2, Suit.Diamonds),
            new Card(2, Suit.Clubs),
            new Card(3, Suit.Hearts),
            new Card(4, Suit.Spades),
            new Card(5, Suit.Diamonds),
        });

        var highCard = _rating.HandRating(new List<Card>
        {
            new Card(2, Suit.Diamonds),
            new Card(4, Suit.Clubs),
            new Card(6, Suit.Hearts),
            new Card(8, Suit.Spades),
            new Card(10, Suit.Diamonds),
        });

        // Verify base scores are in correct order
        Assert.That(straightFlush, Is.GreaterThan(fourOfAKind), "Straight Flush > Four of a Kind");
        Assert.That(fourOfAKind, Is.GreaterThan(fullHouse), "Four of a Kind > Full House");
        Assert.That(fullHouse, Is.GreaterThan(flush), "Full House > Flush");
        Assert.That(flush, Is.GreaterThan(straight), "Flush > Straight");
        Assert.That(straight, Is.GreaterThan(threeOfAKind), "Straight > Three of a Kind");
        Assert.That(threeOfAKind, Is.GreaterThan(twoPair), "Three of a Kind > Two Pair");
        Assert.That(twoPair, Is.GreaterThan(onePair), "Two Pair > One Pair");
        Assert.That(onePair, Is.GreaterThan(highCard), "One Pair > High Card");

        // Print scores for debugging
        TestContext.WriteLine($"Straight Flush: {straightFlush}");
        TestContext.WriteLine($"Four of a Kind: {fourOfAKind}");
        TestContext.WriteLine($"Full House: {fullHouse}");
        TestContext.WriteLine($"Flush: {flush}");
        TestContext.WriteLine($"Straight: {straight}");
        TestContext.WriteLine($"Three of a Kind: {threeOfAKind}");
        TestContext.WriteLine($"Two Pair: {twoPair}");
        TestContext.WriteLine($"One Pair: {onePair}");
        TestContext.WriteLine($"High Card: {highCard}");
    }

    #endregion

    #region High Card Ace Bug Fix Tests

    [Test]
    public void HighCard_AceShouldBeatQueen_WhenBothAreHighCards()
    {
        // This is the exact scenario reported by the user:
        // Player cards: A 5
        // Community cards: 2 6 3 Q 9
        // Expected: Ace high, NOT Queen high
        var cards = new List<Card>
        {
            new Card(1, Suit.Hearts),    // Ace
            new Card(5, Suit.Clubs),     // 5
            new Card(2, Suit.Diamonds),  // 2
            new Card(6, Suit.Spades),    // 6
            new Card(3, Suit.Hearts),    // 3
            new Card(12, Suit.Clubs),    // Queen
            new Card(9, Suit.Diamonds)   // 9
        };

        // Verify it's actually a high card hand (no pairs, straights, etc.)
        Assert.That(_rating.HasSinglePair(cards), Is.False, "Should not have a pair");
        Assert.That(_rating.HasStraight(cards), Is.False, "Should not have a straight");
        Assert.That(_rating.HasFlush(cards), Is.False, "Should not have a flush");

        // Check the high card
        var highCard = _rating.HighCard(cards);
        Assert.That(highCard.Rank, Is.EqualTo(1), "High card should be Ace (rank 1)");

        // Check the description
        var description = _rating.GetHandDescription(cards);
        Assert.That(description, Is.EqualTo("High Card Ace"),
            $"Description should be 'High Card Ace', not '{description}'");

        // Verify the scoring also correctly identifies Ace as highest
        var score = _rating.HandRating(cards);
        // The score for a high card hand should have Ace (14) as the highest kicker
        // Base score is 1 * 100000000 = 100000000
        // First kicker (Ace=14) at position 100^3 = 14000000
        // So minimum score should be > 114000000
        Assert.That(score, Is.GreaterThan(114000000), "Score should reflect Ace as highest card");
    }

    [Test]
    public void HighCard_ShouldCorrectlyOrderAllRanks()
    {
        // Test that Ace is correctly identified as highest card
        var aceHigh = new List<Card>
        {
            new Card(1, Suit.Hearts),   // Ace
            new Card(13, Suit.Clubs),   // King
            new Card(11, Suit.Diamonds), // Jack
            new Card(8, Suit.Spades),   // 8
            new Card(4, Suit.Hearts)    // 4
        };

        var kingHigh = new List<Card>
        {
            new Card(13, Suit.Hearts),  // King
            new Card(12, Suit.Clubs),   // Queen
            new Card(11, Suit.Diamonds), // Jack
            new Card(8, Suit.Spades),   // 8
            new Card(4, Suit.Hearts)    // 4
        };

        var aceHighCard = _rating.HighCard(aceHigh);
        var kingHighCard = _rating.HighCard(kingHigh);

        Assert.That(aceHighCard.Rank, Is.EqualTo(1), "Ace should be identified as high card");
        Assert.That(kingHighCard.Rank, Is.EqualTo(13), "King should be identified as high card");

        // Verify scoring
        var aceScore = _rating.HandRating(aceHigh);
        var kingScore = _rating.HandRating(kingHigh);

        Assert.That(aceScore, Is.GreaterThan(kingScore),
            "Ace high should score higher than King high");

        // Verify descriptions
        Assert.That(_rating.GetHandDescription(aceHigh), Is.EqualTo("High Card Ace"));
        Assert.That(_rating.GetHandDescription(kingHigh), Is.EqualTo("High Card King"));
    }

    #endregion
}
