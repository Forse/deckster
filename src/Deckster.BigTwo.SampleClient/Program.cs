using Deckster.Client;
using Deckster.Client.Games.BigTwo;
using Microsoft.Extensions.Configuration;

namespace Deckster.BigTwo.SampleClient;

class Program
{
    public static async Task<int> Main(string[] argz)
    {
        var builder = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .AddJsonFile("appsettings.local.json", optional: true, reloadOnChange: true);
        var config = builder.Build();
        var settings = config.GetSection("Deckster").Get<DecksterSettings>();
        if (settings == null)
        {
            throw new Exception("OMG APPSETTINGS IZ NULLZ");
        }

        try
        {
            using var cts = new CancellationTokenSource();
            Console.CancelKeyPress += (_, _) => cts.Cancel();

            var deckster = await DecksterClient.LogInOrRegisterAsync(
                settings.ServerUrl ?? throw new ArgumentException($"{nameof(settings.ServerUrl)} is required"),
                "BigTwo Player",
                "password123");

            string? gamename = null;
            while (gamename == null)
            {
                Console.WriteLine("Enter game name:");
                gamename = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(gamename))
                {
                    Console.WriteLine("Not nearly good enough.");
                }
            }

            var game = await deckster.BigTwo().CreateAndJoinAsync(gamename, cts.Token);
            var interactive = new BigTwoInteractive(game);
            await interactive.PlayAsync();

            return 0;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return 1;
        }
    }
}
