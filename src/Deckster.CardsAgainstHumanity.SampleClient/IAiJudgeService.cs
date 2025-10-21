using Deckster.Core.Games.CardsAgainstHumanity;

namespace Deckster.CardsAgainstHumanity.SampleClient;

public interface IAiJudgeService
{
    Task<int> PickFunniestCombinationAsync(BlackCard blackCard, List<List<WhiteCard>> whiteCombinations);
    Task<List<WhiteCard>> SelectBestWhiteCardsAsync(BlackCard blackCard, List<WhiteCard> availableCards, int count);
    
    // New methods with reasoning
    Task<JudgeResult> PickFunniestCombinationWithReasoningAsync(BlackCard blackCard, List<List<WhiteCard>> whiteCombinations);
    Task<SelectionResult> SelectBestWhiteCardsWithReasoningAsync(BlackCard blackCard, List<WhiteCard> availableCards, int count);
}