using System.Diagnostics.CodeAnalysis;
using Deckster.Client.Games.Hearts;
using Deckster.Core.Games.Common;
using Deckster.Games.Hearts;
using Deckster.Hearts.SampleClient;
using Deckster.Server.Data;
using Deckster.Server.Games.Common.Fakes;

namespace Deckster.Server.Games.Hearts;

public sealed class HeartsGameHost(IRepo repo, ILoggerFactory loggerFactory)
    : StandardGameHost<HeartsGame>(repo, loggerFactory, new HeartsGameProjection(), 4)
{
    public override string GameType { get; } = "Hearts";
    private readonly List<HeartsPoorAi> _bots = [];

    public override Task StartAsync()
    {
        // fill remaining slots with bots.
        while (TryAddBot(out _)) ;
        
        return base.StartAsync();
    }

    public override bool TryAddBot([MaybeNullWhen(true)] out string error)
    {
        if (Players.Count >= 4)
        {
            error = "Too many players";
            return false;
        }
        
        var channel = new InMemoryChannel
        {
            Player = new PlayerData
            {
                Id   = Guid.NewGuid(),
                Name = TestUserNames.Random()
            }
        };
        
        var bot = new HeartsPoorAi(new HeartsClient(channel));
        _bots.Add(bot);
        
        Console.WriteLine($"Added bot {channel.Player.Name}");
        return TryAddPlayer(channel, out error);
    }
}