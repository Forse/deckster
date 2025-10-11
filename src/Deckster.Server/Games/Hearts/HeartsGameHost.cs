using System.Diagnostics.CodeAnalysis;
using Deckster.Client.Games.Hearts;
using Deckster.Core.Games.Common;
using Deckster.Games;
using Deckster.Games.Hearts;
using Deckster.Hearts.SampleClient;
using Deckster.Server.Communication;
using Deckster.Server.Data;
using Deckster.Server.Games.Common.Fakes;

namespace Deckster.Server.Games.Hearts;

public class HeartsGameHost : StandardGameHost<HeartsGame>
{
    public override string GameType => "Hearts";

    private readonly List<HeartsPoorAi> _bots = [];
    private bool _hasAutoAddedBots = false;

    public HeartsGameHost(IRepo repo, ILoggerFactory loggerFactory) : base(repo, loggerFactory, new HeartsProjection(), 4)
    {
    }

    public override bool TryAddPlayer(IServerChannel channel, [MaybeNullWhen(true)] out string error)
    {
        // Call base method to add the player
        if (!base.TryAddPlayer(channel, out error))
        {
            return false;
        }

        Logger.LogInformation("Player {PlayerName} joined. Current player count: {Count}", channel.Player.Name, Players.Count);

        // Auto-add 3 bots when the first human player joins
        if (!_hasAutoAddedBots && Players.Count == 1)
        {
            _hasAutoAddedBots = true;
            Logger.LogInformation("First player joined. Auto-adding 3 bots...");

            for (int i = 0; i < 3; i++)
            {
                if (TryAddBot(out var botError))
                {
                    Logger.LogInformation("Bot {Number} added successfully", i + 1);
                }
                else
                {
                    Logger.LogError("Failed to add bot {Number}: {Error}", i + 1, botError);
                }
            }
        }

        // Auto-start game when we have 4 players
        if (Players.Count == 4 && State == GameState.Waiting)
        {
            Logger.LogInformation("4 players reached. Auto-starting game...");
            _ = Task.Run(async () =>
            {
                try
                {
                    await Task.Delay(1000); // Small delay to ensure all connections are ready
                    await StartAsync();
                    Logger.LogInformation("Game started successfully");
                }
                catch (Exception ex)
                {
                    Logger.LogError(ex, "Failed to auto-start game");
                }
            });
        }

        return true;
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
        return base.TryAddPlayer(channel, out error);
    }
}
