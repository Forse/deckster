using Deckster.Core.Collections;
using Deckster.Core.Games.CardsAgainstHumanity;

namespace Deckster.CardsAgainstHumanity.SampleClient;

public class RandomJudgeService : IAiJudgeService
{
    public Task<int> PickFunniestCombinationAsync(BlackCard blackCard, List<List<WhiteCard>> whiteCombinations)
    {
        var randomIndex = Random.Shared.Next(0, whiteCombinations.Count);
        return Task.FromResult(randomIndex);
    }

    public Task<List<WhiteCard>> SelectBestWhiteCardsAsync(BlackCard blackCard, List<WhiteCard> availableCards, int count)
    {
        var selected = availableCards.KnuthShuffle().Take(count).ToList();
        return Task.FromResult(selected);
    }
}