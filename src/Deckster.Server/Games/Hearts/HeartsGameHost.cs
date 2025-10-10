using System.Diagnostics.CodeAnalysis;
using Deckster.Games.Hearts;
using Deckster.Server.Data;

namespace Deckster.Server.Games.Hearts;

public class HeartsGameHost : StandardGameHost<HeartsGame>
{
    public override string GameType => "Hearts";

    public HeartsGameHost(IRepo repo, ILoggerFactory loggerFactory) : base(repo, loggerFactory, new HeartsProjection(), 4)
    {
    }

    public override bool TryAddBot([MaybeNullWhen(true)] out string error)
    {
        error = "Bots are not yet supported for Hearts";
        return false;
    }
}
