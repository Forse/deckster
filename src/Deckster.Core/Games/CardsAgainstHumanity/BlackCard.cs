using System.Text;

namespace Deckster.Core.Games.CardsAgainstHumanity;

public record BlackCard(Guid Id, string Text)
{
    private const string Blank = "______";
    
    public int BlankCount { get; } = Text.Contains(Blank) ? Text.Split(Blank).Length - 1 : 1;

    public string FormatText(List<WhiteCard> whiteCards)
    {
        if (!Text.Contains(Blank))
        {
            return $"{Text} {whiteCards[0].Text}";
        }
        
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