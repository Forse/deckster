using Deckster.Client.Games.BigTwo;
using Deckster.Core.Games.BigTwo;
using Deckster.Core.Games.Common;

namespace Deckster.BigTwo.SampleClient;

public class BigTwoInteractive
{
    private PlayerViewOfGame _playerViewOfGame = new();
    private readonly TaskCompletionSource _tcs = new();
    private readonly BigTwoClient _client;

    public BigTwoInteractive(BigTwoClient client)
    {
        _client = client;
        client.GameStarted += OnGameStarted;
        client.ItsYourTurn += OnItsYourTurn;
        client.PlayerPutCards += OnPlayerPutCards;
        client.PlayerPassed += OnPlayerPassed;
        client.PlayerIsDone += OnPlayerIsDone;
        client.AllOtherPlayersPassed += OnAllOtherPlayersPassed;
        client.GameEnded += OnGameEnded;
    }

    public Task PlayAsync() => _tcs.Task;

    private void OnGameEnded(GameEndedNotification obj)
    {
        Console.WriteLine($"==> Game ended! Winner: {obj.WinnerName}");
        _tcs.SetResult();
    }

    private void OnAllOtherPlayersPassed(AllOtherPlayersPassedNotification obj)
    {
        Console.WriteLine("==> All other players passed. You can play any valid combination!");
    }

    private void OnPlayerIsDone(PlayerIsDoneNotification obj)
    {
        var player = GetPlayer(obj.PlayerId);
        Console.WriteLine($"==> {player?.Name ?? "Player"} is done!");
    }

    private void OnPlayerPassed(PlayerPassedNotification obj)
    {
        var player = GetPlayer(obj.PlayerId);
        Console.WriteLine($"==> {player?.Name ?? "Player"} passed");
    }

    private OtherBigTwoPlayer? GetPlayer(Guid playerId)
    {
        return _playerViewOfGame.OtherPlayers.FirstOrDefault(p => p.PlayerId == playerId);
    }

    private void OnPlayerPutCards(PlayerPutCardsNotification obj)
    {
        var player = GetPlayer(obj.PlayerId);
        var cardsStr = string.Join(", ", obj.Cards);
        Console.WriteLine($"==> {player?.Name ?? "Player"} played: {cardsStr}");
    }

    private async void OnItsYourTurn(ItsYourTurnNotification obj)
    {
        Console.WriteLine("\n==> IT'S YOUR TURN!");
        await DoSomethingInteractive(obj.PlayerViewOfGame);
    }

    private async Task DoSomethingInteractive(PlayerViewOfGame view)
    {
        _playerViewOfGame = view;

        Console.WriteLine("\n--- Your Hand ---");
        for (int i = 0; i < view.Cards.Count; i++)
        {
            Console.WriteLine($"{i + 1}: {view.Cards[i]}");
        }

        if (view.TopOfPile.Count > 0)
        {
            var topCardsStr = string.Join(", ", view.TopOfPile);
            Console.WriteLine($"\nTop of pile: {topCardsStr}");
        }
        else
        {
            Console.WriteLine("\nFirst play of the game (must include 3♦)");
        }

        Console.WriteLine("\nOther Players:");
        foreach (var player in view.OtherPlayers)
        {
            Console.WriteLine($"  {player.Name}: {player.NumberOfCards} cards");
        }

        Console.WriteLine("\nEnter card numbers separated by spaces (e.g., '1 2 3') or 'p' to pass:");
        var input = Console.ReadLine();

        if (string.IsNullOrWhiteSpace(input))
        {
            Console.WriteLine("Invalid input. Try again.");
            await DoSomethingInteractive(view);
            return;
        }

        if (input.ToLower() == "p")
        {
            var result = await _client.PassAsync();
            if (result.HasError)
            {
                Console.WriteLine($"Error: {result.Error}");
                await DoSomethingInteractive(view);
            }
            return;
        }

        var indices = input.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => int.TryParse(s, out var n) ? n : (int?)null)
            .Where(n => n.HasValue)
            .Select(n => n!.Value - 1)
            .ToList();

        if (indices.Count == 0 || indices.Any(i => i < 0 || i >= view.Cards.Count))
        {
            Console.WriteLine("Invalid card selection. Try again.");
            await DoSomethingInteractive(view);
            return;
        }

        var cardsToPlay = indices.Select(i => view.Cards[i]).ToList();
        var playResult = await _client.PlayCardsAsync(cardsToPlay);

        if (playResult.HasError)
        {
            Console.WriteLine($"Error: {playResult.Error}");
            await DoSomethingInteractive(view);
        }
    }

    private void OnGameStarted(GameStartedNotification notification)
    {
        Console.WriteLine("==> Game started! Get ready to play Big Two!");
    }
}
