using System.Diagnostics.CodeAnalysis;
using Deckster.Games.BigTwo;
using Deckster.Server.Data;

namespace Deckster.Server.Games.BigTwo;

public class BigTwoGameHost : StandardGameHost<BigTwoGame>
{
    public override string GameType => "BigTwo";

    public BigTwoGameHost(IRepo repo, ILoggerFactory loggerFactory) : base(repo, loggerFactory, new BigTwoProjection(), 4)
    {
    }

    public override bool TryAddBot([MaybeNullWhen(true)] out string error)
    {
        error = "Bots are not implemented for Big Two";
        return false;
    }
}
