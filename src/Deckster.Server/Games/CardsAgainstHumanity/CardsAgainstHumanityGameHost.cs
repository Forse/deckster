using System.Diagnostics.CodeAnalysis;
using Deckster.CardsAgainstHumanity.SampleClient;
using Deckster.Client.Games.CardsAgainstHumanity;
using Deckster.Core.Games.Common;
using Deckster.Games.CardsAgainstHumanity;
using Deckster.Server.Data;
using Deckster.Server.Games.Common.Fakes;

namespace Deckster.Server.Games.CardsAgainstHumanity;

public class CardsAgainstHumanityGameHost : StandardGameHost<CardsAgainstHumanityGame>
{
    public override string GameType => "CardsAgainstHumanity";
    
    private readonly List<CardsAgainstHumanityPoorAi> _bots = [];
    
    public CardsAgainstHumanityGameHost(IRepo repo, ILoggerFactory loggerFactory) : base(repo, loggerFactory, new CardsAgainstHumanityProjection(), 10)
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
        var bot = new CardsAgainstHumanityPoorAi(new CardsAgainstHumanityClient(channel));
        _bots.Add(bot);
        return TryAddPlayer(channel, out error);
    }
}