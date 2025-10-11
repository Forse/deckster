using Deckster.Core.Games.Common;
using System.Numerics;

namespace Deckster.Games.TexasHoldEm;

public class TexasHoldEmPlayer
{
    public TexasHoldEmPlayer(Guid id, string name, int stackSize)
    {
        Id = id;
        Name = name;
        StackSize = stackSize;
    }

    public Guid Id { get; init; }
    public string Name { get; init; }
    public List<Card> Cards { get; init; } = [];

    public static readonly TexasHoldEmPlayer Null = new(Guid.Empty, "Ing. Kognito", 0);

    public int StackSize { get; private set; }
    public int CurrentRoundBet { get; private set; }
    public int CurrentStreetBet { get; private set; }  // Bet amount for current street only
    public bool IsAllIn { get; private set; }
    public bool HasFolded { get; private set; }
    public bool HasChecked { get; private set; }
    public bool HasActedThisStreet { get; internal set; }
    public bool IsEliminated { get; private set; }

    public int HandScore(List<Card> communityCards)
    {
        var allCards = Cards.Concat(communityCards).ToList();
        Console.WriteLine($"HandScore for {Name}: Hole cards={Cards.Count}, Community cards={communityCards.Count}, Total={allCards.Count}");
        var score = new TexasHoldEmHandRating().HandRating(allCards);
        Console.WriteLine($"  Score: {score}");
        return score;
    }

    public string HandDescription(List<Card> communityCards)
    {
        var allCards = Cards.Concat(communityCards).ToList();
        return new TexasHoldEmHandRating().GetHandDescription(allCards);
    }

    public void Check()
    {
        HasChecked = true;
        HasActedThisStreet = true;
    }

    public void Fold()
    {
        HasFolded = true;
        HasActedThisStreet = true;
    }

    public void Bet(int betSize)
    {
        if (StackSize > betSize)
        {
            StackSize -= betSize;
            CurrentRoundBet += betSize;
            CurrentStreetBet += betSize;
        }
        else
        {
            CurrentRoundBet += StackSize;
            CurrentStreetBet += StackSize;
            StackSize = 0;
            IsAllIn = true;
        }
        HasActedThisStreet = true;
    }

    public bool IsStillInRound() => !IsEliminated && !HasFolded;
    public void ResetRound(List<Card> cards, int blindSize)
    {
        CurrentRoundBet = 0;
        CurrentStreetBet = 0;
        HasFolded = false;
        HasChecked = false;
        HasActedThisStreet = false;
        IsAllIn = false;
        if (StackSize < blindSize)
        {
            IsEliminated = true;
        }

        Cards.Clear();
        Cards.AddRange(cards);
    }

    public void GiveWinnings(int winnings)
    {
        StackSize += winnings;
    }

    public void ResetStreet()
    {
        // Reset betting state for new street (flop, turn, river)
        // but keep CurrentRoundBet since it accumulates throughout the hand
        CurrentStreetBet = 0;  // Reset street-specific bet amount
        HasChecked = false;
        HasActedThisStreet = false;
    }
}
