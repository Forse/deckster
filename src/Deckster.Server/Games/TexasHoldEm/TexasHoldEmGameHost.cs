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

    private readonly List<TexasHoldEmHybridBot> _hybridBots = [];
    private readonly List<TexasHoldEmPureLLMBot> _pureLLMBots = [];
    private readonly IOllamaService _ollamaService;
    private readonly ILogger<HybridPokerAI> _hybridAILogger;
    private readonly ILogger<PureLLMPokerAI> _pureLLMAILogger;
    private readonly ILogger<TexasHoldEmHybridBot> _hybridBotLogger;
    private readonly ILogger<TexasHoldEmPureLLMBot> _pureLLMBotLogger;
    private int _botCounter = 0;

    public TexasHoldEmGameHost(
        IRepo repo,
        ILoggerFactory loggerFactory,
        IOllamaService ollamaService) : base(repo, loggerFactory, new TexasHoldEmProjection(), 8)
    {
        _ollamaService = ollamaService;
        _hybridAILogger = loggerFactory.CreateLogger<HybridPokerAI>();
        _pureLLMAILogger = loggerFactory.CreateLogger<PureLLMPokerAI>();
        _hybridBotLogger = loggerFactory.CreateLogger<TexasHoldEmHybridBot>();
        _pureLLMBotLogger = loggerFactory.CreateLogger<TexasHoldEmPureLLMBot>();
    }

    public override bool TryAddBot([MaybeNullWhen(true)] out string error)
    {
        // Alternate between Hybrid and Pure LLM bots
        _botCounter++;
        bool usePureLLM = _botCounter % 2 == 0;

        if (usePureLLM)
        {
            return TryAddPureLLMBot(out error);
        }
        else
        {
            return TryAddHybridBot(out error);
        }
    }

    private bool TryAddHybridBot([MaybeNullWhen(true)] out string error)
    {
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
        var hybridAI = new HybridPokerAI(_ollamaService, strategy, _hybridAILogger, personality.Name, useLLM: true);

        // Create bot client
        var client = new TexasHoldEmClient(channel);
        var bot = new TexasHoldEmHybridBot(client, hybridAI, _hybridBotLogger);

        _hybridBots.Add(bot);

        Logger.LogInformation("Adding HYBRID bot: {Name} ({Style} - {Description})",
            personality.Name, personality.Style, personality.Description);

        return TryAddPlayer(channel, out error);
    }

    private bool TryAddPureLLMBot([MaybeNullWhen(true)] out string error)
    {
        var personality = LLMBotPersonalities.GetRandom();

        var channel = new InMemoryChannel
        {
            Player = new PlayerData
            {
                Id = Guid.NewGuid(),
                Name = personality.Name
            }
        };

        // Create pure LLM AI
        var pureLLMAI = new PureLLMPokerAI(_ollamaService, _pureLLMAILogger, personality.Name, personality.Personality);

        // Create bot client
        var client = new TexasHoldEmClient(channel);
        var bot = new TexasHoldEmPureLLMBot(client, pureLLMAI, _pureLLMBotLogger);

        _pureLLMBots.Add(bot);

        Logger.LogInformation("Adding PURE LLM bot: {Name} - {Personality}",
            personality.Name, personality.Personality);

        return TryAddPlayer(channel, out error);
    }
}