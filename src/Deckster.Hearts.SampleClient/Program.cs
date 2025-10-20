// See https://aka.ms/new-console-template for more information

using Deckster.Client;
using Deckster.Client.Games.Hearts;
using Deckster.Hearts.SampleClient;

var cts = new CancellationTokenSource();

Console.CancelKeyPress += (_,_) => { cts.Cancel(); };

var deckster = await DecksterClient.LogInOrRegisterAsync(
    "http://localhost:13992",
    "Kamuf Larsen",
    "hest");

var client = deckster.Hearts();

var gameName = $"hearts{Guid.CreateVersion7():N}";

await client.CreateAsync(gameName, cts.Token);
await using var game = await client.JoinAsync(gameName, cts.Token);

var ai = new HeartsPoorAi(game);

await client.StartGameAsync(gameName, cts.Token);

await ai.PlayAsync(cts.Token);

