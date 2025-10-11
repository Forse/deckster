using Deckster.Client;
using Deckster.Client.Games.TexasHoldEm;
using Deckster.Client.Logging;
using Deckster.Core.Games.Common;
using Deckster.Core.Games.TexasHoldEm;
using Microsoft.Extensions.Logging;

namespace Deckster.TexasHoldEm.SampleClient;

/// <summary>
/// Automated test runner that plays a full Texas Hold'em game with all bots until someone wins
/// </summary>
public class TestRunner
{
    private static readonly ILogger Logger = Log.Factory.CreateLogger("TexasTestRunner");

    public static async Task<int> RunFullGameTest(string[] args)
    {
        try
        {
            Console.WriteLine("===================================");
            Console.WriteLine("Texas Hold'em Automated Test Runner");
            Console.WriteLine("===================================\n");

            var numberOfBots = args.Length > 0 && int.TryParse(args[0], out var n) ? n : 4;
            var gameName = $"test-game-{Guid.NewGuid():N}";
            var serverUrl = "http://localhost:13992";

            using var cts = new CancellationTokenSource();
            Console.CancelKeyPress += (s, e) =>
            {
                if (cts.IsCancellationRequested) return;
                Logger.LogWarning("Cancellation requested...");
                cts.Cancel();
                e.Cancel = true;
            };

            Logger.LogInformation("🎮 Starting Texas Hold'em test with {BotCount} bots", numberOfBots);
            Logger.LogInformation("📍 Server URL: {ServerUrl}", serverUrl);
            Logger.LogInformation("🎲 Game name: {GameName}", gameName);

            // Create a spectator client to monitor the game
            var spectator = await DecksterClient.LogInOrRegisterAsync(serverUrl, "Spectator", "password");
            var spectatorClient = spectator.TexasHoldEm();

            // Create the game
            Logger.LogInformation("Creating game...");
            var gameInfo = await spectatorClient.CreateAsync(gameName, cts.Token);
            Logger.LogInformation("✅ Game created successfully");

            // Add all bots
            Logger.LogInformation("Adding {Count} bots to the game...", numberOfBots);
            for (var i = 1; i <= numberOfBots; i++)
            {
                await spectatorClient.AddBotAsync(gameName, cts.Token);
                Logger.LogInformation("  🤖 Bot {Number}/{Total} added", i, numberOfBots);
            }

            // Join as spectator to monitor the game
            Logger.LogInformation("Joining as spectator...");
            await using var spectatorGame = await spectatorClient.SpectateAsync(gameName, cts.Token);

            // Track game progress
            var roundCount = 0;
            var gameEnded = false;
            var playerChips = new Dictionary<string, int>();
            var playerNames = new List<string>();

            // Set up event handlers
            spectatorGame.GameStarted += (notification) =>
            {
                Logger.LogInformation("🏁 GAME STARTED!");
                Logger.LogInformation("  Big blind: {BigBlind}", notification.PlayerViewOfGame?.BigBlind);

                // Initialize player tracking
                if (notification.PlayerViewOfGame?.OtherPlayers != null)
                {
                    foreach (var player in notification.PlayerViewOfGame.OtherPlayers)
                    {
                        playerChips[player.Name] = player.StackSize;
                        playerNames.Add(player.Name);
                        Logger.LogInformation("  Player {Name}: {Chips} chips", player.Name, player.StackSize);
                    }
                }
            };

            spectatorGame.RoundStarted += (notification) =>
            {
                roundCount++;
                Logger.LogInformation("🔄 ROUND {Round} STARTED", roundCount);

                // Update chip counts
                if (notification.PlayerViewOfGame?.OtherPlayers != null)
                {
                    foreach (var player in notification.PlayerViewOfGame.OtherPlayers)
                    {
                        playerChips[player.Name] = player.StackSize;
                    }
                }
            };

            spectatorGame.RoundEnded += (notification) =>
            {
                Logger.LogInformation("🏆 ROUND {Round} ENDED - Winner: {Winner} won {Winnings} chips with {Hand}",
                    roundCount, notification.WinnerName, notification.Winnings, notification.HandDescription);

                // Show all player hands
                if (notification.AllPlayerHands != null)
                {
                    Logger.LogInformation("  Showdown:");
                    foreach (var hand in notification.AllPlayerHands.OrderByDescending(h => h.HandRank))
                    {
                        if (!hand.HasFolded)
                        {
                            var cards = string.Join(" ", hand.Cards.Select(c => $"{GetCardSymbol(c)}"));
                            Logger.LogInformation("    {Name}: {Cards} - {Description} (Score: {Score})",
                                hand.PlayerName, cards, hand.HandDescription, hand.HandRank);
                        }
                        else
                        {
                            Logger.LogInformation("    {Name}: FOLDED", hand.PlayerName);
                        }
                    }
                }

                // Check remaining players
                var activePlayers = playerChips.Where(p => p.Value > 0).ToList();
                Logger.LogInformation("  Active players: {Count}", activePlayers.Count);
                foreach (var player in activePlayers)
                {
                    Logger.LogInformation("    {Name} has {Chips} chips", player.Key, player.Value);
                }
            };

            spectatorGame.NewCardsRevealed += (notification) =>
            {
                var cards = string.Join(" ", notification.Cards.Select(c => $"{GetCardSymbol(c)}"));
                Logger.LogInformation("🎴 New cards revealed: {Cards}", cards);
            };

            spectatorGame.PlayerBetted += (notification) =>
            {
                Logger.LogInformation("  💰 Player bet {Amount}", notification.BetSize);
            };

            spectatorGame.PlayerCalled += (notification) =>
            {
                Logger.LogInformation("  📞 Player called");
            };

            spectatorGame.PlayerChecked += (notification) =>
            {
                Logger.LogInformation("  ✔️ Player checked");
            };

            spectatorGame.PlayerFolded += (notification) =>
            {
                Logger.LogInformation("  🏳️ Player folded");
            };

            spectatorGame.PlayerAllIn += (notification) =>
            {
                Logger.LogInformation("  🎰 Player went ALL IN!");
            };

            spectatorGame.GameEnded += (notification) =>
            {
                gameEnded = true;
                Logger.LogInformation("🎮 GAME ENDED!");
            };

            // Start the game
            Logger.LogInformation("Starting the game...");
            await spectatorClient.StartGameAsync(gameName, cts.Token);

            // Wait for the game to end
            var timeout = TimeSpan.FromMinutes(10);
            var startTime = DateTime.UtcNow;

            while (!gameEnded && !cts.Token.IsCancellationRequested)
            {
                await Task.Delay(1000, cts.Token);

                if (DateTime.UtcNow - startTime > timeout)
                {
                    Logger.LogError("⏱️ Game timeout after {Timeout} minutes", timeout.TotalMinutes);
                    break;
                }
            }

            if (gameEnded)
            {
                Logger.LogInformation("✅ Game completed successfully after {Rounds} rounds!", roundCount);

                // Determine final winner
                var finalStandings = playerChips.OrderByDescending(p => p.Value).ToList();
                if (finalStandings.Any())
                {
                    Logger.LogInformation("📊 Final Standings:");
                    for (int i = 0; i < finalStandings.Count; i++)
                    {
                        var place = i + 1;
                        var medal = place switch
                        {
                            1 => "🥇",
                            2 => "🥈",
                            3 => "🥉",
                            _ => $"{place}."
                        };
                        Logger.LogInformation("{Medal} {Name} with {Chips} chips",
                            medal, finalStandings[i].Key, finalStandings[i].Value);
                    }
                }
            }
            else
            {
                Logger.LogWarning("⚠️ Game did not complete normally");
            }

            return 0;
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "❌ Test failed with error");
            Console.WriteLine($"Error: {ex}");
            return 1;
        }
    }

    private static string GetCardSymbol(Card card)
    {
        var rank = card.Rank switch
        {
            1 => "A",
            11 => "J",
            12 => "Q",
            13 => "K",
            _ => card.Rank.ToString()
        };

        var suit = card.Suit switch
        {
            Suit.Clubs => "♣",
            Suit.Diamonds => "♦",
            Suit.Hearts => "♥",
            Suit.Spades => "♠",
            _ => "?"
        };

        return $"{rank}{suit}";
    }
}