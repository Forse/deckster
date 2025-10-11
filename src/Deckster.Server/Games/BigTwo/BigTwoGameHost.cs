using System.Diagnostics.CodeAnalysis;
using Deckster.BigTwo.SampleClient;
using Deckster.Client.Games.BigTwo;
using Deckster.Core.Games.Common;
using Deckster.Games.BigTwo;
using Deckster.Server.Data;
using Deckster.Server.Games.Common.Fakes;

namespace Deckster.Server.Games.BigTwo;

public class BigTwoGameHost : StandardGameHost<BigTwoGame>
{
    public override string GameType => "BigTwo";

    private readonly List<BigTwoPoorAi> _bots = [];

    public BigTwoGameHost(IRepo repo, ILoggerFactory loggerFactory) : base(repo, loggerFactory, new BigTwoProjection(), 4)
    {
    }

    public override bool TryAddBot([MaybeNullWhen(true)] out string error)
    {
        var channel = new InMemoryChannel
        {
            Player = new PlayerData
            {
                Id = Guid.NewGuid(),
                Name = TestUserNames.Random()
            }
        };
        var bot = new BigTwoPoorAi(new BigTwoClient(channel));
        _bots.Add(bot);
        return TryAddPlayer(channel, out error);
    }
}
