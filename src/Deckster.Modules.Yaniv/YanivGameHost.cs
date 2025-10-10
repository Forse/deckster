using System.Diagnostics.CodeAnalysis;
using Deckster.Client.Games.Yaniv;
using Deckster.Core.Games.Common;
using Deckster.Games.Yaniv;
using Deckster.Modules.Yaniv.Bots;
using Deckster.Server.Data;
using Deckster.Server.Games;
using Deckster.Server.Games.Common.Fakes;
using Microsoft.Extensions.Logging;

namespace Deckster.Modules.Yaniv;

public class YanivGameHost : StandardGameHost<YanivGame>
{
    private readonly List<YanivPoorAi> _bots = [];

    public YanivGameHost(IRepo repo, ILoggerFactory loggerFactory)
        : base(repo, loggerFactory, new YanivProjection(), 5)
    {
    }

    public override string GameType => "Yaniv";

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
        var bot = new YanivPoorAi(new YanivClient(channel), LoggerFactory.CreateLogger($"Yaniv {channel.Player.Name}"));
        _bots.Add(bot);
        return TryAddPlayer(channel, out error);
    }
}
