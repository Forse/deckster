using System.Diagnostics.CodeAnalysis;
using Deckster.Client.Games.TexasHoldEm;
using Deckster.Core.Games.Common;
using Deckster.Games.TexasHoldEm;
using Deckster.Server.Data;
using Deckster.Server.Games.Common.Fakes;
using Deckster.Server.AI;

namespace Deckster.Server.Games.TexasHoldEm;

public class TexasHoldEmGameHost : StandardGameHost<TexasHoldEmGame>
{
    public override string GameType => "TexasHoldEm";

    private readonly List<TexasHoldEmHybridBot> _bots = [];
    private readonly IOllamaService _ollamaService;
    private readonly ILogger<HybridPokerAI> _aiLogger;
    private readonly ILogger<TexasHoldEmHybridBot> _botLogger;

    public TexasHoldEmGameHost(
        IRepo repo,
        ILoggerFactory loggerFactory,
        IOllamaService ollamaService) : base(repo, loggerFactory, new TexasHoldEmProjection(), 9)
    {
        _ollamaService = ollamaService;
        _aiLogger = loggerFactory.CreateLogger<HybridPokerAI>();
        _botLogger = loggerFactory.CreateLogger<TexasHoldEmHybridBot>();
    }

    public override bool TryAddBot([MaybeNullWhen(true)] out string error)
    {
        // Get random bot personality for variety
        var personality = BotPersonalities.GetRandom();

        var channel = new InMemoryChannel
        {
            Player = new PlayerData
            {
                Id = Guid.NewGuid(),
                Name = personality.Name
            }
        };

        // Create strategy and hybrid AI
        var strategy = new PokerStrategy(personality.Style);
        var hybridAI = new HybridPokerAI(_ollamaService, strategy, _aiLogger, personality.Name, useLLM: true);

        // Create bot client
        var client = new TexasHoldEmClient(channel);
        var bot = new TexasHoldEmHybridBot(client, hybridAI, _botLogger);

        _bots.Add(bot);

        Logger.LogInformation("Adding bot: {Name} ({Style} - {Description})",
            personality.Name, personality.Style, personality.Description);

        return TryAddPlayer(channel, out error);
    }
}