using Deckster.Client;
using Deckster.Client.Games.CardsAgainstHumanity;
using Deckster.Client.Logging;
using Microsoft.Extensions.Logging;

namespace Deckster.CardsAgainstHumanity.SampleClient;

class Program
{
    static async Task<int> Main(string[] args)
    {
        try
        {
            using var cts = new CancellationTokenSource();
            Console.CancelKeyPress += (s, e) =>
            {
                if (cts.IsCancellationRequested)
                {
                    return;
                }
                cts.Cancel();
            };
            
            var logger = Log.Factory.CreateLogger("CardsAgainstHumanity");
            const string gameName = "my-game";
            var deckster = await DecksterClient.LogInOrRegisterAsync("http://localhost:13992", "Kamuf Larsen", "hest");
            var client = deckster.CardsAgainstHumanity();
            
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
            var ai = new CardsAgainstHumanityPoorAi(game);
            logger.LogInformation("Starting game");
            await client.StartGameAsync(gameName, cts.Token);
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