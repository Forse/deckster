using Deckster.Core.Games.Common;
using Deckster.Games.TruthOrTrump;
using Deckster.Server.Data;
using Deckster.Server.Games.Common.Fakes;
using System.Diagnostics.CodeAnalysis;

namespace Deckster.Server.Games.TruthOrTrump
{
    public class TruthOrTrumpGameHost : StandardGameHost<TruthOrTrumpGame>
    {
        public override string GameType => "TruthOrTrump";
       // private readonly List<TruthOrTrumpPoorAi> _bots = [];
        public TruthOrTrumpGameHost(IRepo repo, ILoggerFactory loggerFactory) : base(repo, loggerFactory, new TruthOrTrumpProjection(), 6)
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
            //var bot = new TruthOrTrumpPoorAi(new TruthOrTrumpClient(channel));
            //_bots.Add(bot);
            return TryAddPlayer(channel, out error);
        }
    }
}
