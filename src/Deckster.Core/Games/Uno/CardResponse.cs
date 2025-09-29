using Deckster.Core.Protocol;

namespace Deckster.Core.Games.Uno;

public class UnoCardResponse : DecksterResponse
{
    public required UnoCard Card { get; init; }
    
    public static UnoCardResponse CreateError(string error)
    {
        return new UnoCardResponse
        {
            Error = error,
            Card = new UnoCard(UnoValue.Zero, UnoColor.Red)
        };
    }
}