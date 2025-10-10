using Deckster.Client;
using Deckster.Client.Games.Hearts;
using Deckster.Client.Logging;
using Microsoft.Extensions.Logging;

namespace Deckster.Hearts.SampleClient;

class Program
{
    public static async Task<int> Main(string[] argz)
    {
        try
        {
            var logger = Log.Factory.CreateLogger("Hearts");
            const string gameName = "my-hearts-game";
            using var cts = new CancellationTokenSource();
            Console.CancelKeyPress += (s, e) =>
            {
                if (cts.IsCancellationRequested)
                {
                    return;
                }
                cts.Cancel();
            };

            var deckster = await DecksterClient.LogInOrRegisterAsync("http://localhost:13992", "Hearts Player", "hest");
            var client = deckster.Hearts();
            logger.LogInformation("Creating game {name}", gameName);
            var info = await client.CreateAsync(gameName, cts.Token);
            logger.LogInformation("Adding bots");

            // Hearts needs exactly 4 players, so add 3 bots
            for (var ii = 0; ii < 3; ii++)
            {
                await client.AddBotAsync(gameName, cts.Token);
            }

            logger.LogInformation("Joining game {name}", gameName);
            await using var game = await client.JoinAsync(gameName, cts.Token);

            logger.LogInformation("Using ai");
            var ai = new HeartsPoorAi(game);
            logger.LogInformation("Starting game");
            await client.StartGameAsync(gameName, cts.Token);
            logger.LogInformation("Playing game");
            await ai.PlayAsync(cts.Token);

            return 0;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return 1;
        }
    }
}
