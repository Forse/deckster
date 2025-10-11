using Deckster.Client.Logging;
using Deckster.Client;
using Deckster.Client.Games.TexasHoldEm;
using Microsoft.Extensions.Logging;

namespace Deckster.TexasHoldEm.SampleClient;

internal class Program
{
    public static async Task<int> Main(string[] argz)
    {
        // Check for test mode
        if (argz.Length > 0 && (argz[0] == "--test" || argz[0] == "-t"))
        {
            Console.WriteLine("Running in test mode with all bots...");
            // Pass remaining arguments to test runner
            var testArgs = argz.Length > 1 ? argz.Skip(1).ToArray() : Array.Empty<string>();
            return await TestRunner.RunFullGameTest(testArgs);
        }

        // Show usage if help is requested
        if (argz.Length > 0 && (argz[0] == "--help" || argz[0] == "-h"))
        {
            Console.WriteLine("Texas Hold'em Sample Client");
            Console.WriteLine("Usage:");
            Console.WriteLine("  dotnet run              - Run normal client with 1 human + 3 bots");
            Console.WriteLine("  dotnet run --test [n]   - Run test mode with n bots (default: 4)");
            Console.WriteLine("  dotnet run --help       - Show this help message");
            return 0;
        }

        try
        {
            var logger = Log.Factory.CreateLogger("TexasHoldEm");
            const string gameName = "my-texas-game";
            using var cts = new CancellationTokenSource();
            Console.CancelKeyPress += (s, e) =>
            {
                if (cts.IsCancellationRequested)
                {
                    return;
                }

                cts.Cancel();
            };

            var deckster = await DecksterClient.LogInOrRegisterAsync("http://localhost:13992", "Kamuf Larsen", "hest");
            var client = deckster.TexasHoldEm();
            logger.LogInformation("Creating game {name}", gameName);
            var info = await client.CreateAsync(gameName, cts.Token);
            logger.LogInformation("Adding bot");

            for (var ii = 0; ii < 3; ii++)
            {
                await client.AddBotAsync(gameName, cts.Token);
            }

            logger.LogInformation("Joining game {name}", gameName);
            await using var game = await client.JoinAsync(gameName, cts.Token);

            logger.LogInformation("Using ai");
            var ai = new TexasHoldEmPoorAi(game);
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

