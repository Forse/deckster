using System.Diagnostics.CodeAnalysis;
using Deckster.Client.Games.Hearts;
using Deckster.Core.Games.Common;
using Deckster.Games.Hearts;
using Deckster.Hearts.SampleClient;
using Deckster.Server.Data;
using Deckster.Server.Games.Common.Fakes;

namespace Deckster.Server.Games.Hearts;

public class HeartsGameHost : StandardGameHost<HeartsGame>
{
    public override string GameType => "Hearts";

    private readonly List<HeartsPoorAi> _bots = [];

    public HeartsGameHost(IRepo repo, ILoggerFactory loggerFactory) : base(repo, loggerFactory, new HeartsProjection(), 4)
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
        var bot = new HeartsPoorAi(new HeartsClient(channel));
        _bots.Add(bot);
        return TryAddPlayer(channel, out error);
    }
}
