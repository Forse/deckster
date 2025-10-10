using System.Text;

namespace Deckster.Core.Games.CardsAgainstHumanity;

public record BlackCard(string Text)
{
    private const string Blank = "______";
    
    public int BlankCount { get; } = Text.Split(Blank).Length - 1;

    public string FormatText(List<WhiteCard> whiteCards)
    {
        var builder = new StringBuilder();
        var parts = Text.Split(Blank);
        
        var ii = 0;
        foreach (var part in parts)
        {
            builder.Append(part);
            if (ii < whiteCards.Count)
            {
                builder.Append(whiteCards[ii].Text);
                ii++;
            }
        }
        return builder.ToString();
    }
}