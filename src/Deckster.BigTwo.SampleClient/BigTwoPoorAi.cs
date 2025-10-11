using Deckster.Client.Games.BigTwo;
using Deckster.Client.Logging;
using Deckster.Core.Games.BigTwo;
using Deckster.Core.Games.Common;
using Microsoft.Extensions.Logging;

namespace Deckster.BigTwo.SampleClient;

public class BigTwoPoorAi
{
    private readonly ILogger _logger;
    private readonly BigTwoClient _client;
    private readonly TaskCompletionSource _tcs = new();
    private PlayerViewOfGame _view = new();

    public BigTwoPoorAi(BigTwoClient client)
    {
        _client = client;
        _logger = Log.Factory.CreateLogger(client.PlayerData.Name);

        client.GameStarted += GameStarted;
        client.PlayerPassed += PlayerPassed;
        client.PlayerPutCards += PlayerPutCards;
        client.AllOtherPlayersPassed += AllOtherPlayersPassed;
        client.GameEnded += GameEnded;
        client.ItsYourTurn += ItsMyTurn;
        client.PlayerIsDone += PlayerIsDone;
    }

    private void GameStarted(GameStartedNotification notification)
    {
        _logger.LogInformation("Game started. GameId: {id}", notification.GameId);
    }

    private void GameEnded(GameEndedNotification notification)
    {
        _logger.LogInformation("Game ended. Winner: {winner}", notification.WinnerName);
        _tcs.SetResult();
    }

    private void PlayerPassed(PlayerPassedNotification notification)
    {
        _logger.LogTrace("Player {player} passed", notification.PlayerId);
    }

    private void PlayerPutCards(PlayerPutCardsNotification notification)
    {
        _logger.LogInformation("Player {player} put cards: {cards}",
            notification.PlayerId,
            string.Join(", ", notification.Cards));
    }

    private void AllOtherPlayersPassed(AllOtherPlayersPassedNotification notification)
    {
        _logger.LogInformation("All other players passed. I can play anything!");
    }

    private void PlayerIsDone(PlayerIsDoneNotification notification)
    {
        _logger.LogInformation("Player {player} is done!", notification.PlayerId);
    }

    private async void ItsMyTurn(ItsYourTurnNotification notification)
    {
        try
        {
            _view = notification.PlayerViewOfGame;
            _logger.LogInformation("It's my turn. I have {count} cards: {cards}",
                _view.Cards.Count,
                string.Join(", ", _view.Cards.OrderBy(c => GetBigTwoRank(c.Rank)).ThenBy(c => c.Suit)));

            if (_view.TopOfPile.Count > 0)
            {
                _logger.LogInformation("Top of pile: {cards}", string.Join(", ", _view.TopOfPile));
            }
            else
            {
                _logger.LogInformation("No cards on pile - I can play anything");
            }

            // Try to find valid cards to play
            var validPlay = FindValidPlay();

            if (validPlay != null && validPlay.Count > 0)
            {
                _logger.LogInformation("Playing cards: {cards}", string.Join(", ", validPlay));
                var response = await _client.PlayCardsAsync(new PlayCardsRequest { Cards = validPlay });
                _view = response;
            }
            else
            {
                _logger.LogInformation("No valid play found, passing");
                var response = await _client.PassAsync(new PassRequest());
                _view = response;
            }
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error during turn");
        }
    }

    private List<Card>? FindValidPlay()
    {
        var sortedCards = _view.Cards
            .OrderBy(c => GetBigTwoRank(c.Rank))
            .ThenBy(c => c.Suit)
            .ToList();

        // If no cards on pile, we can play anything
        // But we must play the 3 of diamonds if we have it (first play of game)
        if (_view.TopOfPile.Count == 0)
        {
            var threeOfDiamonds = sortedCards.FirstOrDefault(c => c.Rank == 3 && c.Suit == Suit.Diamonds);
            if (threeOfDiamonds != default)
            {
                _logger.LogDebug("First play - must play 3 of diamonds");
                // Try to play as a pair or triple if possible
                var threes = sortedCards.Where(c => c.Rank == 3).ToList();
                if (threes.Count >= 2)
                {
                    return threes.Take(2).ToList();
                }
                return new List<Card> { threeOfDiamonds };
            }

            // Play lowest single card
            return new List<Card> { sortedCards.First() };
        }

        // Match the number of cards on pile
        int playSize = _view.TopOfPile.Count;

        if (playSize == 1)
        {
            // Play single card higher than top card
            return FindHigherSingle(sortedCards);
        }
        else if (playSize == 2)
        {
            // Play pair higher than top pair
            return FindHigherPair(sortedCards);
        }
        else if (playSize == 3)
        {
            // Play triple higher than top triple
            return FindHigherTriple(sortedCards);
        }
        else if (playSize == 5)
        {
            // Play 5-card combination higher than top combination
            return FindHigherFiveCardHand(sortedCards);
        }

        return null;
    }

    private List<Card>? FindHigherSingle(List<Card> cards)
    {
        var topCard = _view.TopOfPile[0];
        var topRank = GetBigTwoRank(topCard.Rank);
        var topSuit = GetBigTwoSuit(topCard.Suit);

        foreach (var card in cards)
        {
            var cardRank = GetBigTwoRank(card.Rank);

            // Compare rank first
            if (cardRank > topRank)
            {
                return new List<Card> { card };
            }

            // Same rank - compare suit using Big Two ordering
            if (cardRank == topRank && GetBigTwoSuit(card.Suit) > topSuit)
            {
                return new List<Card> { card };
            }
        }

        return null;
    }

    private List<Card>? FindHigherPair(List<Card> cards)
    {
        var topPair = _view.TopOfPile.OrderBy(c => GetBigTwoSuit(c.Suit)).ToList();
        var topRank = GetBigTwoRank(topPair[0].Rank);
        var topHighestSuit = GetBigTwoSuit(topPair[1].Suit);

        var pairs = cards
            .GroupBy(c => c.Rank)
            .Where(g => g.Count() >= 2)
            .Select(g => g.OrderBy(c => GetBigTwoSuit(c.Suit)).Take(2).ToList())
            .ToList();

        foreach (var pair in pairs)
        {
            var pairRank = GetBigTwoRank(pair[0].Rank);
            var pairHighestSuit = GetBigTwoSuit(pair[1].Suit);

            if (pairRank > topRank || (pairRank == topRank && pairHighestSuit > topHighestSuit))
            {
                return pair;
            }
        }

        return null;
    }

    private List<Card>? FindHigherTriple(List<Card> cards)
    {
        var topTriple = _view.TopOfPile.OrderBy(c => GetBigTwoSuit(c.Suit)).ToList();
        var topRank = GetBigTwoRank(topTriple[0].Rank);
        var topHighestSuit = GetBigTwoSuit(topTriple[2].Suit);

        var triples = cards
            .GroupBy(c => c.Rank)
            .Where(g => g.Count() >= 3)
            .Select(g => g.OrderBy(c => GetBigTwoSuit(c.Suit)).Take(3).ToList())
            .ToList();

        foreach (var triple in triples)
        {
            var tripleRank = GetBigTwoRank(triple[0].Rank);
            var tripleHighestSuit = GetBigTwoSuit(triple[2].Suit);

            if (tripleRank > topRank || (tripleRank == topRank && tripleHighestSuit > topHighestSuit))
            {
                return triple;
            }
        }

        return null;
    }

    private List<Card>? FindHigherFiveCardHand(List<Card> cards)
    {
        // This is simplified - just try to find any valid 5-card combination
        // A smarter bot would analyze the top hand and beat it specifically

        // Try straight flush (best)
        var straightFlush = FindStraightFlush(cards);
        if (straightFlush != null) return straightFlush;

        // Try four of a kind
        var fourOfAKind = FindFourOfAKind(cards);
        if (fourOfAKind != null) return fourOfAKind;

        // Try full house
        var fullHouse = FindFullHouse(cards);
        if (fullHouse != null) return fullHouse;

        // Try flush
        var flush = FindFlush(cards);
        if (flush != null) return flush;

        // Try straight
        var straight = FindStraight(cards);
        if (straight != null) return straight;

        return null;
    }

    private List<Card>? FindStraight(List<Card> cards)
    {
        for (int i = 0; i <= cards.Count - 5; i++)
        {
            var potential = cards.Skip(i).Take(5).ToList();
            var ranks = potential.Select(c => GetBigTwoRank(c.Rank)).Distinct().OrderBy(r => r).ToList();

            if (ranks.Count == 5)
            {
                bool isStraight = true;
                for (int j = 1; j < ranks.Count; j++)
                {
                    if (ranks[j] != ranks[j - 1] + 1)
                    {
                        isStraight = false;
                        break;
                    }
                }
                if (isStraight) return potential;
            }
        }
        return null;
    }

    private List<Card>? FindFlush(List<Card> cards)
    {
        var bySuit = cards.GroupBy(c => c.Suit);
        foreach (var suit in bySuit)
        {
            if (suit.Count() >= 5)
            {
                return suit.Take(5).ToList();
            }
        }
        return null;
    }

    private List<Card>? FindFullHouse(List<Card> cards)
    {
        var byRank = cards.GroupBy(c => c.Rank).ToList();
        var triple = byRank.FirstOrDefault(g => g.Count() >= 3);
        var pair = byRank.FirstOrDefault(g => g.Count() >= 2 && g.Key != triple?.Key);

        if (triple != null && pair != null)
        {
            return triple.Take(3).Concat(pair.Take(2)).ToList();
        }
        return null;
    }

    private List<Card>? FindFourOfAKind(List<Card> cards)
    {
        var byRank = cards.GroupBy(c => c.Rank);
        var fourOfKind = byRank.FirstOrDefault(g => g.Count() == 4);

        if (fourOfKind != null)
        {
            var remaining = cards.Except(fourOfKind).FirstOrDefault();
            if (remaining != default)
            {
                return fourOfKind.Concat(new[] { remaining }).ToList();
            }
        }
        return null;
    }

    private List<Card>? FindStraightFlush(List<Card> cards)
    {
        var bySuit = cards.GroupBy(c => c.Suit);
        foreach (var suit in bySuit)
        {
            if (suit.Count() >= 5)
            {
                var straight = FindStraight(suit.ToList());
                if (straight != null) return straight;
            }
        }
        return null;
    }

    private static int GetBigTwoRank(int rank)
    {
        return rank switch
        {
            2 => 15,  // 2 is highest
            1 => 14,  // Ace is second highest
            _ => rank // All others stay the same
        };
    }

    private static int GetBigTwoSuit(Suit suit)
    {
        // Enum order: Clubs=0, Diamonds=1, Hearts=2, Spades=3
        // Big Two order: Diamonds=0, Clubs=1, Hearts=2, Spades=3
        return suit switch
        {
            Suit.Diamonds => 0,
            Suit.Clubs => 1,
            Suit.Hearts => 2,
            Suit.Spades => 3,
            _ => throw new ArgumentOutOfRangeException(nameof(suit))
        };
    }

    public Task PlayAsync(CancellationToken cancellationToken)
    {
        cancellationToken.Register(_tcs.SetCanceled);
        return _tcs.Task;
    }
}
