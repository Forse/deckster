using Deckster.Core.Games.Common;
using Deckster.Core.Games.TexasHoldEm;
using System.Diagnostics.CodeAnalysis;
using Deckster.Core.Collections;

namespace Deckster.Games.TexasHoldEm;

public class TexasHoldEmGame : GameObject
{
    public event NotifyPlayer<GameStartedNotification>? GameStarted;
    public event NotifyPlayer<ItsYourTurnNotification>? ItsYourTurn;

    public event NotifyPlayer<NewRoundStartedNotification>? RoundStarted;
    public event NotifyAll<RoundEndedNotification>? RoundEnded;

    public event NotifyAll<PlayerBettedNotification>? PlayerBetted;
    public event NotifyAll<PlayerAllInNotification>? PlayerAllIn;
    public event NotifyAll<PlayerCheckedNotification>? PlayerChecked;
    public event NotifyAll<PlayerFoldedNotification>? PlayerFolded;
    public event NotifyAll<PlayerCalledNotification>? PlayerCalled;
    public event NotifyAll<NewCardsRevealed>? NewCardsRevealed;
    public event NotifyAll<GameEndedNotification>? GameEnded;

    // "constants" for game
    public int StartingBigBlind { get; private init; }
    public int StartingStackSize { get; private init; }
    public int NumbersOfRoundsBeforeBlindDoubling { get; private init; }
    public int MaxNumberOfHands { get; private init; }
    public List<TexasHoldEmPlayer> Players { get; init; } = [];

    // Game state
    public bool IsStarted { get; private set; }
    public int StartingPlayerIndex { get; set; }
    public int CurrentPlayerIndex { get; set; }
    public List<Card> Deck { get; private set; } = new();
    public List<Card> CardsInPlay { get; private set; } = new();
    public int CurrentBigBlind { get; private set; }
    public int CurrentSmallBlind { get; private set; }
    public int RoundNumber { get; private set; }
    public int BigBlindPlayerIndex { get; private set; }  // Track big blind player for pre-flop option

    public TexasHoldEmPlayer CurrentPlayer => State == GameState.Finished ? TexasHoldEmPlayer.Null : Players[CurrentPlayerIndex];

    public static TexasHoldEmGame Instantiate(TexasHoldEmCreatedEvent created)
    {
        var game = new TexasHoldEmGame
        {
            Id = created.Id,
            Name = created.Name,
            StartedTime = created.StartedTime,
            Seed = created.InitialSeed,
            Deck = created.Deck,
            Players = created.Players.Select(p => new TexasHoldEmPlayer(p.Id, p.Name, created.StackSize)).ToList(),
            StartingStackSize = created.StackSize,
            StartingBigBlind = created.BigBlindSize,
            NumbersOfRoundsBeforeBlindDoubling = 4,
            MaxNumberOfHands = created.NumberOfRounds,
            IsStarted = false,
            CurrentBigBlind = created.BigBlindSize,
            CurrentSmallBlind = created.BigBlindSize / 2,
    };

        return game;
    }

    private void StartNewRound()
    {
        RoundNumber++;

        if (RoundNumber % NumbersOfRoundsBeforeBlindDoubling == 0)
        {
            CurrentBigBlind *= 2;
            CurrentSmallBlind *= 2;
        }

        Deck.AddRange(CardsInPlay.PopUpTo(CardsInPlay.Count));
        foreach (var player in Players)
        {
            Deck.AddRange(player.Cards.PopUpTo(2));
        }

        Deck = Deck.KnuthShuffle(Seed);

        // Find first non-eliminated player to start from
        CurrentPlayerIndex = StartingPlayerIndex;
        if (CurrentPlayer.IsEliminated)
        {
            CurrentPlayerIndex = GetNextNonEliminatedPlayerIndex(CurrentPlayerIndex);
        }

        foreach (var player in Players)
        {
            var cards = Deck.PopUpTo(2);
            player.ResetRound(cards, CurrentBigBlind);
        }

        // Post small blind
        if (!CurrentPlayer.IsEliminated)
        {
            CurrentPlayer.Bet(CurrentSmallBlind);
            // Blinds are forced bets, but shouldn't count as "acted this street"
            // since the player should still get to act
            CurrentPlayer.HasActedThisStreet = false;
        }

        MoveToNextPlayer();

        // Post big blind
        BigBlindPlayerIndex = CurrentPlayerIndex;  // Track who posted big blind
        if (!CurrentPlayer.IsEliminated)
        {
            CurrentPlayer.Bet(CurrentBigBlind);
            // Big blind gets option to act
            CurrentPlayer.HasActedThisStreet = false;
        }

        MoveToNextPlayer();
    }

    public async Task<PlayerViewOfGame> PlayerBetRequest(BetRequest request)
    {
        IncrementSeed();
        var playerId = request.PlayerId;
        var bet = request.Bet;
        var maxStreetBet = Players.Max(i => i.CurrentStreetBet);

        PlayerViewOfGame response;
        if (!TryGetCurrentPlayer(playerId, out var player))
        {
            response = new PlayerViewOfGame { Error = "It is not your turn" };
            await RespondAsync(playerId, response);
            return response;
        }

        // Bet must either exceed current street bet OR be an all-in
        if (player.CurrentStreetBet + bet <= maxStreetBet && CurrentPlayer.StackSize > bet)
        {
            response = new PlayerViewOfGame { Error = "Insufficient bet. You must raise above the current bet or go all-in." };
            await RespondAsync(playerId, response);
            return response;
        }

        player.Bet(bet);

        response = GetPlayerViewOfGame(player);
        await RespondAsync(playerId, response);

        if (player.IsAllIn)
        {
            await PlayerAllIn.InvokeOrDefault(new PlayerAllInNotification { PlayerId = playerId });
        }
        else
        {
            await PlayerBetted.InvokeOrDefault(new PlayerBettedNotification { BetSize = bet, PlayerId = playerId });
        }

        await MoveToNextPlayerOrFinishAsync();
        return response;
    }

    public async Task<PlayerViewOfGame> PlayerFoldRequest(FoldRequest request)
    {
        IncrementSeed();
        var playerId = request.PlayerId;
       
        PlayerViewOfGame response;
        if (!TryGetCurrentPlayer(playerId, out var player))
        {
            response = new PlayerViewOfGame { Error = "It is not your turn" };
            await RespondAsync(playerId, response);
            return response;
        }

        player.Fold();

        response = GetPlayerViewOfGame(player);
        await RespondAsync(playerId, response);

        await PlayerFolded.InvokeOrDefault(new PlayerFoldedNotification { PlayerId = playerId });

        await MoveToNextPlayerOrFinishAsync();
        return response;
    }

    public async Task<PlayerViewOfGame> PlayerCheckRequest(CheckRequest request)
    {
        IncrementSeed();
        var playerId = request.PlayerId;
        var maxStreetBet = Players.Max(i => i.CurrentStreetBet);

        PlayerViewOfGame response;
        if (!TryGetCurrentPlayer(playerId, out var player))
        {
            response = new PlayerViewOfGame { Error = "It is not your turn" };
            await RespondAsync(playerId, response);
            return response;
        }

        // Can only check if no one has bet on this street OR if you've already matched the street bet
        if (player.CurrentStreetBet != maxStreetBet)
        {
            response = new PlayerViewOfGame { Error = "You can not check if you haven't matched the current street bet" };
            await RespondAsync(playerId, response);
            return response;
        }

        player.Check();

        response = GetPlayerViewOfGame(player);
        await RespondAsync(playerId, response);

        await PlayerChecked.InvokeOrDefault(new PlayerCheckedNotification { PlayerId = playerId });

        await MoveToNextPlayerOrFinishAsync();
        return response;
    }

    public async Task<PlayerViewOfGame> PlayerCallRequest(CallRequest request)
    {
        IncrementSeed();
        var playerId = request.PlayerId;
        var maxStreetBet = Players.Max(i => i.CurrentStreetBet);

        PlayerViewOfGame response;
        if (!TryGetCurrentPlayer(playerId, out var player))
        {
            response = new PlayerViewOfGame { Error = "It is not your turn" };
            await RespondAsync(playerId, response);
            return response;
        }

        // Call needs to match the current street bet
        var amountToCall = maxStreetBet - player.CurrentStreetBet;
        player.Bet(amountToCall);
        
        response = GetPlayerViewOfGame(player);
        await RespondAsync(playerId, response);

        await PlayerCalled.InvokeOrDefault(new PlayerCalledNotification { PlayerId = playerId });
        
        await MoveToNextPlayerOrFinishAsync();
        return response;
    }

    protected override GameState GetState()
    {
        if (!IsStarted)
        {
            return GameState.Waiting;
        }

        var eliminatedPlayers = Players.Where(i => i.IsEliminated).ToList();
        if (eliminatedPlayers.Count == Players.Count - 1)
        {
            return GameState.Finished;
        }

        if (RoundNumber > MaxNumberOfHands)
        {
            return GameState.Finished;
        }

        var playersStillInGame = Players.Where(p => p.IsStillInRound()).ToList();

        // If only one player left (all others folded), round is finished
        if (playersStillInGame.Count == 1)
        {
            return GameState.RoundFinished;
        }

        // Otherwise, round is finished when betting is done and all cards are revealed
        if (IsBettingDone() && CardsInPlay.Count == 5)
        {
            return GameState.RoundFinished;
        }

        return GameState.Running;
    }

    public override async Task StartAsync()
    {
        IsStarted = true;
        StartNewRound();

        foreach (var player in Players)
        {
            await GameStarted.InvokeOrDefault(player.Id, () => new GameStartedNotification
            {
                GameId = Id,
                PlayerViewOfGame = GetPlayerViewOfGame(player)
            });
        }

        await ItsYourTurn.InvokeOrDefault(CurrentPlayer.Id, () => new ItsYourTurnNotification
        {
            PlayerViewOfGame = GetPlayerViewOfGame(CurrentPlayer)
        });
    }

    private bool TryGetCurrentPlayer(Guid playerId, [MaybeNullWhen(false)] out TexasHoldEmPlayer player)
    {
        var p = CurrentPlayer;
        if (p.Id != playerId)
        {
            player = default;
            return false;
        }

        player = p;
        return true;
    }

    private PlayerViewOfGame GetPlayerViewOfGame(TexasHoldEmPlayer player)
    {
        return new PlayerViewOfGame
        {
            Cards = player.Cards,
            CardsOnTable = CardsInPlay,
            StackSize = player.StackSize,
            CurrentBet = player.CurrentRoundBet,
            BigBlind = CurrentBigBlind,
            NumberOfRoundsUntilBigBlindIncreases = -1,
            OtherPlayers = Players.Where(p => p.Id != player.Id).Select(ToOtherPlayer).ToList()
        };
    }

    private static OtherPokerPlayers ToOtherPlayer(TexasHoldEmPlayer player)
    {
        return new OtherPokerPlayers
        {
            PlayerId = player.Id,
            Name = player.Name,
            CurrentBet = player.CurrentRoundBet,
            HasChecked = player.HasChecked,
            HasFolded = player.HasFolded,
            IsAllIn = player.IsAllIn,
            StackSize = player.StackSize,
        };
    }

    private async Task MoveToNextPlayerOrFinishAsync()
    {
        Console.WriteLine($"[MoveToNextPlayerOrFinishAsync] Called. CardsInPlay={CardsInPlay.Count}");

        var gameState = GetState();
        Console.WriteLine($"[MoveToNextPlayerOrFinishAsync] GameState={gameState}");

        if (gameState == GameState.Finished)
        {
            Console.WriteLine($"[MoveToNextPlayerOrFinishAsync] Game finished, ending game");
            await GameEnded.InvokeOrDefault(new GameEndedNotification());
            return;
        }

        if (gameState == GameState.Waiting)
        {
            Console.WriteLine($"[MoveToNextPlayerOrFinishAsync] Game waiting, returning");
            return;
        }

        if (gameState == GameState.RoundFinished)
        {
            var winners = Winners();
            var totalPot = Players.Sum(i => i.CurrentRoundBet);
            var winningsPerPlayer = totalPot / winners.Count;
            var remainder = totalPot % winners.Count;

            // Distribute winnings evenly among winners
            foreach (var winner in winners)
            {
                winner.GiveWinnings(winningsPerPlayer);
            }

            // Give remainder to first winner (arbitrary but fair over time)
            if (remainder > 0)
            {
                winners[0].GiveWinnings(remainder);
            }

            // Collect all player hands for showdown with rankings
            var allPlayerHands = Players.Select(p => new PlayerHand
            {
                PlayerId = p.Id,
                PlayerName = p.Name,
                Cards = p.Cards.ToList(),
                HandDescription = p.HandDescription(CardsInPlay),
                HandRank = p.HandScore(CardsInPlay),
                HasFolded = p.HasFolded
            }).ToList();

            // For notification, use first winner (or show all winners in future)
            var primaryWinner = winners[0];
            var winnerNames = winners.Count > 1
                ? string.Join(" & ", winners.Select(w => w.Name))
                : primaryWinner.Name;

            await RoundEnded.InvokeOrDefault(new RoundEndedNotification
            {
                WinnerId = primaryWinner.Id,
                WinnerName = winnerNames,
                Winnings = winningsPerPlayer + (remainder > 0 ? remainder : 0),
                HandDescription = primaryWinner.HandDescription(CardsInPlay),
                AllPlayerHands = allPlayerHands
            });

            // Give players time to see the winner announcement (8 seconds)
            await Task.Delay(8000);

            StartNewRound();
            var updatedGameState = GetState();
            if (updatedGameState == GameState.Finished)
            {
                await GameEnded.InvokeOrDefault(new GameEndedNotification());
                return;
            }

            foreach (var player in Players)
            {
                await RoundStarted.InvokeOrDefault(player.Id, () => new NewRoundStartedNotification()
                {
                    GameId = Id,
                    PlayerViewOfGame = GetPlayerViewOfGame(player)
                });
            }

            await ItsYourTurn.InvokeOrDefault(CurrentPlayer.Id, new ItsYourTurnNotification
            {
                PlayerViewOfGame = GetPlayerViewOfGame(CurrentPlayer)
            });

            return;
        }

        // Check if there are any players who can still act (not all-in and still in round)
        var playersWhoCanAct = Players.Where(p => p.IsStillInRound() && !p.IsAllIn).ToList();
        Console.WriteLine($"[MoveToNextPlayerOrFinishAsync] Players who can act: {playersWhoCanAct.Count}");
        Console.WriteLine($"[MoveToNextPlayerOrFinishAsync] IsBettingDone: {IsBettingDone()}");

        // If everyone is all-in OR betting is done, reveal cards
        if (playersWhoCanAct.Count == 0 || IsBettingDone())
        {
            Console.WriteLine($"[MoveToNextPlayerOrFinishAsync] Revealing cards (all-in or betting done)");

            List<Card> cards = [];
            if (CardsInPlay.Count == 0)
            {
                cards.AddRange(Deck.PopUpTo(3));
            }
            else
            {
                cards.Add(Deck.Pop());
            }

            CardsInPlay.AddRange(cards);
            Console.WriteLine($"[MoveToNextPlayerOrFinishAsync] Revealed {cards.Count} cards, total on table: {CardsInPlay.Count}");
            await NewCardsRevealed.InvokeOrDefault(new NewCardsRevealed { Cards = cards });

            // Reset betting street for all players (new betting round)
            foreach (var player in Players)
            {
                player.ResetStreet();
            }
            Console.WriteLine($"[MoveToNextPlayerOrFinishAsync] Reset betting street for all players");

            // Re-check after revealing cards
            playersWhoCanAct = Players.Where(p => p.IsStillInRound() && !p.IsAllIn).ToList();

            if (playersWhoCanAct.Any())
            {
                Console.WriteLine($"[MoveToNextPlayerOrFinishAsync] Starting new betting round with {playersWhoCanAct.Count} players");
                // There are players who can still act, so start new betting round
                CurrentPlayerIndex = StartingPlayerIndex;
                if (!CurrentPlayer.IsStillInRound() || CurrentPlayer.IsAllIn)
                {
                    CurrentPlayerIndex = GetNextPlayerIndex();
                }

                await ItsYourTurn.InvokeOrDefault(CurrentPlayer.Id, new ItsYourTurnNotification
                {
                    PlayerViewOfGame = GetPlayerViewOfGame(CurrentPlayer)
                });
            }
            else
            {
                Console.WriteLine($"[MoveToNextPlayerOrFinishAsync] Everyone all-in, continuing to reveal cards");
                // Everyone is all-in, continue revealing cards automatically until river
                // Add a delay so players can see each card being revealed
                await Task.Delay(2000);
                await MoveToNextPlayerOrFinishAsync();
            }
        }
        else
        {
            Console.WriteLine($"[MoveToNextPlayerOrFinishAsync] Moving to next player (betting not done)");
            // Betting not done and there are players who can act - move to next player
            MoveToNextPlayer();
            await ItsYourTurn.InvokeOrDefault(CurrentPlayer.Id, new ItsYourTurnNotification
            {
                PlayerViewOfGame = GetPlayerViewOfGame(CurrentPlayer)
            });
        }
    }

    private void MoveToNextPlayer()
    {
        CurrentPlayerIndex = GetNextPlayerIndex();
    }

    private int GetNextPlayerIndex()
    {
        var index = CurrentPlayerIndex;
        var attempts = 0;
        var maxAttempts = Players.Count;
        var foundNext = false;

        // Get the current maximum street bet to determine who needs to act
        // Include all-in players in max bet calculation since others need to match their bet
        var playersStillInGame = Players.Where(p => p.IsStillInRound()).ToList();
        var currentMaxStreetBet = playersStillInGame.Any() ? playersStillInGame.Max(p => p.CurrentStreetBet) : 0;

        Console.WriteLine($"[GetNextPlayerIndex] Starting from player index {CurrentPlayerIndex}");
        Console.WriteLine($"[GetNextPlayerIndex] Current max street bet: {currentMaxStreetBet}");
        Console.WriteLine($"[GetNextPlayerIndex] Player states:");
        for (int i = 0; i < Players.Count; i++)
        {
            var p = Players[i];
            Console.WriteLine($"  Player {i} ({p.Name}): Eliminated={p.IsEliminated}, IsStillInRound={p.IsStillInRound()}, IsAllIn={p.IsAllIn}, HasFolded={p.HasFolded}, CurrentStreetBet={p.CurrentStreetBet}, HasActedThisStreet={p.HasActedThisStreet}");
        }

        while (!foundNext && attempts < maxAttempts)
        {
            index++;
            attempts++;

            if (index >= Players.Count)
            {
                index = 0;
            }

            var player = Players[index];

            // A player needs to act if they:
            // 1. Are still in the round (not folded/eliminated)
            // 2. Are not all-in
            // 3. Either:
            //    a. Haven't acted this street yet, OR
            //    b. Have acted but haven't matched the current street bet (due to a raise)
            if (!player.IsEliminated && player.IsStillInRound() && !player.IsAllIn)
            {
                // Check if this player needs to act
                if (!player.HasActedThisStreet || player.CurrentStreetBet < currentMaxStreetBet)
                {
                    foundNext = true;
                    Console.WriteLine($"[GetNextPlayerIndex] Player {index} ({player.Name}) needs to act: HasActedThisStreet={player.HasActedThisStreet}, CurrentStreetBet={player.CurrentStreetBet}, MaxBet={currentMaxStreetBet}");
                }
            }
        }

        // If we couldn't find a valid next player, return current index
        // This can happen when everyone is all-in or eliminated
        if (!foundNext)
        {
            Console.WriteLine($"[GetNextPlayerIndex] WARNING: Could not find next player! Returning current index {CurrentPlayerIndex}");
            Console.WriteLine($"[GetNextPlayerIndex] Game may be stuck. State: CardsInPlay={CardsInPlay.Count}, IsBettingDone={IsBettingDone()}");
            return CurrentPlayerIndex;
        }

        Console.WriteLine($"[GetNextPlayerIndex] Found next player: index {index} ({Players[index].Name})");
        return index;
    }

    private int GetNextNonEliminatedPlayerIndex(int startIndex)
    {
        var index = startIndex;
        var attempts = 0;
        var maxAttempts = Players.Count;

        while (attempts < maxAttempts)
        {
            index++;
            attempts++;

            if (index >= Players.Count)
            {
                index = 0;
            }

            if (!Players[index].IsEliminated)
            {
                return index;
            }
        }

        // If all players are eliminated (shouldn't happen), return start index
        return startIndex;
    }

    private bool IsBettingDone()
    {
        var playersStillInGame = Players.Where(p => p.IsStillInRound()).ToList();
        Console.WriteLine($"[IsBettingDone] Players still in game: {playersStillInGame.Count}");

        if (playersStillInGame.Count == 1)
        {
            Console.WriteLine($"[IsBettingDone] Only 1 player left, betting done");
            return true;
        }

        var currentStreetBet = playersStillInGame.Max(i => i.CurrentStreetBet);
        Console.WriteLine($"[IsBettingDone] Current max street bet: {currentStreetBet}");

        // Check if we're pre-flop (no community cards yet)
        bool isPreFlop = CardsInPlay.Count == 0;

        // Check if all players have either:
        // 1. Matched the current street bet AND acted this street, OR
        // 2. Are all-in
        foreach (var player in playersStillInGame)
        {
            Console.WriteLine($"[IsBettingDone] Checking {player.Name}: CurrentStreetBet={player.CurrentStreetBet}, IsAllIn={player.IsAllIn}, HasActedThisStreet={player.HasActedThisStreet}");

            if (player.IsAllIn)
            {
                continue;
            }

            // Special case: Pre-flop big blind option
            // Big blind gets to act even if everyone just called the big blind
            if (isPreFlop && Players.IndexOf(player) == BigBlindPlayerIndex)
            {
                // Big blind needs to have acted if:
                // 1. Someone raised beyond the big blind, OR
                // 2. They've already had their option (HasActedThisStreet is true)
                if (currentStreetBet > CurrentBigBlind || player.HasActedThisStreet)
                {
                    // Big blind must have acted
                    if (!player.HasActedThisStreet)
                    {
                        Console.WriteLine($"[IsBettingDone] Big blind {player.Name} hasn't acted after raise, betting NOT done");
                        return false;
                    }
                }
                else
                {
                    // Everyone just called the big blind, big blind gets option
                    if (!player.HasActedThisStreet)
                    {
                        Console.WriteLine($"[IsBettingDone] Big blind {player.Name} hasn't had option yet, betting NOT done");
                        return false;
                    }
                }
            }
            else
            {
                // Non-big-blind players must have acted this street
                if (!player.HasActedThisStreet)
                {
                    Console.WriteLine($"[IsBettingDone] {player.Name} hasn't acted this street, betting NOT done");
                    return false;
                }
            }

            if (player.CurrentStreetBet != currentStreetBet)
            {
                Console.WriteLine($"[IsBettingDone] {player.Name} hasn't matched the street bet, betting NOT done");
                return false;
            }
        }

        Console.WriteLine($"[IsBettingDone] All players matched and acted or all-in, betting done");
        return true;
    }

    private List<TexasHoldEmPlayer> Winners()
    {
        var playersStillInGame = Players.Where(p => p.IsStillInRound()).ToList();
        if (playersStillInGame.Count == 1)
        {
            return playersStillInGame;
        }

        // Find the highest score
        var highestScore = playersStillInGame.Max(p => p.HandScore(CardsInPlay));

        // Return all players with that score (handles ties)
        return playersStillInGame
            .Where(p => p.HandScore(CardsInPlay) == highestScore)
            .ToList();
    }
}