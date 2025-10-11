using System.Diagnostics.CodeAnalysis;
using Deckster.Core.Collections;
using Deckster.Core.Games.Common;
using Deckster.Core.Games.Hearts;

namespace Deckster.Games.Hearts;

public class HeartsGame : GameObject
{
    public event NotifyPlayer<GameStartedNotification>? GameStarted;
    public event NotifyAll<PassingPhaseStartedNotification>? PassingPhaseStarted;
    public event NotifyPlayer<AllPlayersPassedNotification>? AllPlayersPassed;
    public event NotifyAll<PlayerPassedCardsNotification>? PlayerPassedCards;
    public event NotifyPlayer<ItsYourTurnNotification>? ItsYourTurn;
    public event NotifyAll<ItsPlayersTurnNotification>? ItsPlayersTurn;
    public event NotifyAll<PlayerPlayedCardNotification>? PlayerPlayedCard;
    public event NotifyAll<TrickCompletedNotification>? TrickCompleted;
    public event NotifyAll<RoundEndedNotification>? RoundEnded;
    public event NotifyAll<GameEndedNotification>? GameEnded;
    public event NotifyAll<HeartsAreBrokenNotification>? HeartsWereBroken;

    public List<Card> Deck { get; init; } = [];
    public List<HeartsPlayer> Players { get; init; } = [];
    public int CurrentPlayerIndex { get; set; }
    public int RoundNumber { get; set; } = 1;
    public bool HeartsAreBroken { get; set; }
    public List<CardPlay> CurrentTrick { get; init; } = [];
    public Suit? LeadSuit { get; set; }
    public bool IsFirstTrick { get; set; } = true;
    public GamePhase Phase { get; set; } = GamePhase.Passing;

    protected override GameState GetState()
    {
        return Players.Any(p => p.TotalScore >= 100) ? GameState.Finished : GameState.Running;
    }

    public HeartsPlayer CurrentPlayer => Phase == GamePhase.Playing ? Players[CurrentPlayerIndex] : HeartsPlayer.Null;

    public PassDirection CurrentPassDirection =>
        RoundNumber % 4 == 1 ? PassDirection.Left :
        RoundNumber % 4 == 2 ? PassDirection.Right :
        RoundNumber % 4 == 3 ? PassDirection.Across :
        PassDirection.None;

    public static HeartsGame Instantiate(HeartsGameCreatedEvent created)
    {
        var game = new HeartsGame
        {
            Id = created.Id,
            Name = created.Name,
            StartedTime = created.StartedTime,
            Seed = created.InitialSeed,
            Deck = created.Deck,
            Players = created.Players.Select(p => new HeartsPlayer
            {
                Id = p.Id,
                Name = p.Name
            }).ToList()
        };
        game.DealCards();
        return game;
    }

    private void DealCards()
    {
        var cardIndex = 0;
        foreach (var player in Players)
        {
            player.Cards.Clear();
            for (var i = 0; i < 13; i++)
            {
                player.Cards.Add(Deck[cardIndex++]);
            }
            player.Cards.Sort();
        }
    }

    public async Task<PassCardsResponse> PassCards(PassCardsRequest request)
    {
        IncrementSeed();
        var playerId = request.PlayerId;

        if (!TryGetPlayer(playerId, out var player))
        {
            var errorResponse = new PassCardsResponse { Error = "Player not found" };
            await RespondAsync(playerId, errorResponse);
            return errorResponse;
        }

        if (Phase != GamePhase.Passing)
        {
            var errorResponse = new PassCardsResponse { Error = "Not in passing phase" };
            await RespondAsync(playerId, errorResponse);
            return errorResponse;
        }

        if (CurrentPassDirection == PassDirection.None)
        {
            var errorResponse = new PassCardsResponse { Error = "No passing this round" };
            await RespondAsync(playerId, errorResponse);
            return errorResponse;
        }

        if (player.HasPassed)
        {
            var errorResponse = new PassCardsResponse { Error = "You have already passed cards" };
            await RespondAsync(playerId, errorResponse);
            return errorResponse;
        }

        if (request.Cards.Count != 3)
        {
            var errorResponse = new PassCardsResponse { Error = "You must pass exactly 3 cards" };
            await RespondAsync(playerId, errorResponse);
            return errorResponse;
        }

        if (request.Cards.Any(c => !player.HasCard(c)))
        {
            var errorResponse = new PassCardsResponse { Error = "You don't have all those cards" };
            await RespondAsync(playerId, errorResponse);
            return errorResponse;
        }

        player.CardsToPass.AddRange(request.Cards);
        player.HasPassed = true;

        await PlayerPassedCards.InvokeOrDefault(() => new PlayerPassedCardsNotification
        {
            PlayerId = playerId
        });

        if (Players.All(p => p.HasPassed))
        {
            DistributePassedCards();

            foreach (var p in Players)
            {
                var receivedCards = p.CardsToPass.ToList();
                var response = new PassCardsResponse { ReceivedCards = receivedCards };
                await RespondAsync(p.Id, response);
                await AllPlayersPassed.InvokeOrDefault(p.Id, () => new AllPlayersPassedNotification
                {
                    ReceivedCards = receivedCards
                });
            }

            await StartPlayingPhaseAsync();
        }
        else
        {
            var response = new PassCardsResponse();
            await RespondAsync(playerId, response);
        }

        return new PassCardsResponse();
    }

    private void DistributePassedCards()
    {
        var passedCards = Players.Select(p => p.CardsToPass.ToList()).ToList();

        for (var i = 0; i < Players.Count; i++)
        {
            var player = Players[i];
            var cardsToReceive = CurrentPassDirection switch
            {
                PassDirection.Left => passedCards[(i + 1) % Players.Count],
                PassDirection.Right => passedCards[(i + Players.Count - 1) % Players.Count],
                PassDirection.Across => passedCards[(i + 2) % Players.Count],
                _ => []
            };

            foreach (var card in player.CardsToPass)
            {
                player.Cards.Remove(card);
            }

            player.Cards.AddRange(cardsToReceive);
            player.Cards.Sort();
            player.CardsToPass.Clear();
        }
    }

    private async Task StartPlayingPhaseAsync()
    {
        Phase = GamePhase.Playing;

        var startingPlayerIndex = Players.FindIndex(p => p.HasTwoOfClubs());
        if (startingPlayerIndex == -1)
        {
            startingPlayerIndex = 0;
        }
        CurrentPlayerIndex = startingPlayerIndex;

        var currentPlayer = CurrentPlayer;
        await ItsYourTurn.InvokeOrDefault(currentPlayer.Id, () => new ItsYourTurnNotification
        {
            PlayerViewOfGame = GetPlayerViewOfGame(currentPlayer)
        });
        await ItsPlayersTurn.InvokeOrDefault(() => new ItsPlayersTurnNotification
        {
            PlayerId = currentPlayer.Id
        });
    }

    public async Task<PlayerViewOfGame> PlayCard(PlayCardRequest request)
    {
        IncrementSeed();
        var playerId = request.PlayerId;
        var card = request.Card;

        if (!TryGetPlayer(playerId, out var player))
        {
            var errorResponse = new PlayerViewOfGame("Player not found");
            await RespondAsync(playerId, errorResponse);
            return errorResponse;
        }

        if (Phase != GamePhase.Playing)
        {
            var errorResponse = new PlayerViewOfGame("Not in playing phase");
            await RespondAsync(playerId, errorResponse);
            return errorResponse;
        }

        if (CurrentPlayer.Id != playerId)
        {
            var errorResponse = new PlayerViewOfGame("It is not your turn");
            await RespondAsync(playerId, errorResponse);
            return errorResponse;
        }

        if (!player.HasCard(card))
        {
            var errorResponse = new PlayerViewOfGame($"You don't have '{card}'");
            await RespondAsync(playerId, errorResponse);
            return errorResponse;
        }

        var validationError = ValidateCardPlay(player, card);
        if (validationError != null)
        {
            var errorResponse = new PlayerViewOfGame(validationError);
            await RespondAsync(playerId, errorResponse);
            return errorResponse;
        }

        player.Cards.Remove(card);
        player.PlayedCard = card;
        CurrentTrick.Add(new CardPlay
        {
            PlayerId = player.Id,
            PlayerName = player.Name,
            Card = card
        });

        if (CurrentTrick.Count == 1)
        {
            LeadSuit = card.Suit;
        }

        // Hearts are broken when a player plays a heart because they couldn't follow suit
        if (!HeartsAreBroken && card.Suit == Suit.Hearts && CurrentTrick.Count > 1)
        {
            // Only break hearts if the player couldn't follow the lead suit
            if (LeadSuit.HasValue && LeadSuit.Value != Suit.Hearts && !player.HasSuit(LeadSuit.Value))
            {
                HeartsAreBroken = true;
                await HeartsWereBroken.InvokeOrDefault(() => new HeartsAreBrokenNotification());
            }
        }

        var response = GetPlayerViewOfGame(player);
        await RespondAsync(playerId, response);

        await PlayerPlayedCard.InvokeOrDefault(() => new PlayerPlayedCardNotification
        {
            PlayerId = playerId,
            Card = card
        });

        if (CurrentTrick.Count == Players.Count)
        {
            await CompleteTrickAsync();
        }
        else
        {
            MoveToNextPlayer();
            var nextPlayer = CurrentPlayer;
            await ItsYourTurn.InvokeOrDefault(nextPlayer.Id, () => new ItsYourTurnNotification
            {
                PlayerViewOfGame = GetPlayerViewOfGame(nextPlayer)
            });
            await ItsPlayersTurn.InvokeOrDefault(() => new ItsPlayersTurnNotification
            {
                PlayerId = nextPlayer.Id
            });
        }

        return response;
    }

    private string? ValidateCardPlay(HeartsPlayer player, Card card)
    {
        if (IsFirstTrick && player.HasTwoOfClubs() && card is not { Suit: Suit.Clubs, Rank: 2 })
        {
            return "You must lead with the Two of Clubs on the first trick";
        }

        if (CurrentTrick.Count == 0)
        {
            if (!HeartsAreBroken && card.Suit == Suit.Hearts && player.Cards.Any(c => c.Suit != Suit.Hearts))
            {
                return "Hearts have not been broken yet";
            }

            if (IsFirstTrick && card.Suit == Suit.Hearts)
            {
                return "Cannot lead with hearts on the first trick";
            }

            if (IsFirstTrick && card is { Suit: Suit.Spades, Rank: 12 })
            {
                return "Cannot lead with Queen of Spades on the first trick";
            }
        }
        else
        {
            if (LeadSuit.HasValue && player.HasSuit(LeadSuit.Value) && card.Suit != LeadSuit.Value)
            {
                return $"You must follow suit ({LeadSuit.Value})";
            }

            if (IsFirstTrick && (card.Suit == Suit.Hearts || card is { Suit: Suit.Spades, Rank: 12 }))
            {
                if (player.Cards.Any(c => c.Suit != Suit.Hearts && c is not { Suit: Suit.Spades, Rank: 12 }))
                {
                    return "Cannot play points on the first trick unless you only have point cards";
                }
            }
        }

        return null;
    }

    private async Task CompleteTrickAsync()
    {
        var winningPlay = CurrentTrick
            .Where(cp => cp.Card.Suit == LeadSuit)
            .OrderByDescending(cp => cp.Card.Rank)
            .First();

        var winnerId = winningPlay.PlayerId;
        var winner = Players.First(p => p.Id == winnerId);

        var points = CurrentTrick.Sum(cp => cp.Card.Suit == Suit.Hearts ? 1 :
                                             cp.Card is { Suit: Suit.Spades, Rank: 12 } ? 13 : 0);
        winner.RoundScore += points;

        await TrickCompleted.InvokeOrDefault(() => new TrickCompletedNotification
        {
            WinnerId = winnerId,
            WinnerName = winner.Name,
            TrickCards = CurrentTrick.ToList(),
            Points = points
        });

        foreach (var player in Players)
        {
            player.ClearPlayedCard();
        }
        CurrentTrick.Clear();
        LeadSuit = null;
        IsFirstTrick = false;

        CurrentPlayerIndex = Players.FindIndex(p => p.Id == winnerId);

        if (Players.All(p => p.Cards.Count == 0))
        {
            await EndRoundAsync();
        }
        else
        {
            var nextPlayer = CurrentPlayer;
            await ItsYourTurn.InvokeOrDefault(nextPlayer.Id, () => new ItsYourTurnNotification
            {
                PlayerViewOfGame = GetPlayerViewOfGame(nextPlayer)
            });
            await ItsPlayersTurn.InvokeOrDefault(() => new ItsPlayersTurnNotification
            {
                PlayerId = nextPlayer.Id
            });
        }
    }

    private async Task EndRoundAsync()
    {
        var moonShooter = Players.FirstOrDefault(p => p.RoundScore == 26);

        if (moonShooter != null)
        {
            foreach (var player in Players.Where(p => p.Id != moonShooter.Id))
            {
                player.TotalScore += 26;
            }
            moonShooter.RoundScore = 0;
        }
        else
        {
            foreach (var player in Players)
            {
                player.TotalScore += player.RoundScore;
            }
        }

        var scores = Players.Select(p => new PlayerScore
        {
            PlayerId = p.Id,
            PlayerName = p.Name,
            RoundScore = p.RoundScore,
            TotalScore = p.TotalScore
        }).ToList();

        await RoundEnded.InvokeOrDefault(() => new RoundEndedNotification
        {
            Scores = scores,
            MoonShooterId = moonShooter?.Id,
            MoonShooterName = moonShooter?.Name
        });

        if (Players.Any(p => p.TotalScore >= 100))
        {
            await EndGameAsync();
        }
        else
        {
            await StartNextRoundAsync();
        }
    }

    private async Task StartNextRoundAsync()
    {
        RoundNumber++;
        HeartsAreBroken = false;
        IsFirstTrick = true;
        Phase = GamePhase.Passing;

        foreach (var player in Players)
        {
            player.RoundScore = 0;
            player.HasPassed = false;
            player.CardsToPass.Clear();
            player.PlayedCard = null;
        }

        DealCards();

        if (CurrentPassDirection == PassDirection.None)
        {
            await StartPlayingPhaseAsync();
        }
        else
        {
            await PassingPhaseStarted.InvokeOrDefault(() => new PassingPhaseStartedNotification
            {
                PassDirection = CurrentPassDirection
            });

            foreach (var player in Players)
            {
                await ItsYourTurn.InvokeOrDefault(player.Id, () => new ItsYourTurnNotification
                {
                    PlayerViewOfGame = GetPlayerViewOfGame(player)
                });
            }
        }
    }

    private async Task EndGameAsync()
    {
        var winner = Players.OrderBy(p => p.TotalScore).First();

        var finalScores = Players.Select(p => new PlayerScore
        {
            PlayerId = p.Id,
            PlayerName = p.Name,
            RoundScore = p.RoundScore,
            TotalScore = p.TotalScore
        }).ToList();

        await GameEnded.InvokeOrDefault(() => new GameEndedNotification
        {
            FinalScores = finalScores,
            WinnerId = winner.Id,
            WinnerName = winner.Name
        });
    }

    private void MoveToNextPlayer()
    {
        CurrentPlayerIndex = (CurrentPlayerIndex + 1) % Players.Count;
    }

    private bool TryGetPlayer(Guid playerId, [MaybeNullWhen(false)] out HeartsPlayer player)
    {
        player = Players.FirstOrDefault(p => p.Id == playerId);
        return player != null;
    }

    private PlayerViewOfGame GetPlayerViewOfGame(HeartsPlayer player)
    {
        return new PlayerViewOfGame
        {
            Cards = player.Cards.ToList(),
            OtherPlayers = Players.Where(p => p.Id != player.Id).Select(p => new OtherHeartsPlayer
            {
                PlayerId = p.Id,
                Name = p.Name,
                NumberOfCards = p.Cards.Count,
                TotalScore = p.TotalScore,
                RoundScore = p.RoundScore,
                PlayedCard = p.PlayedCard
            }).ToList(),
            RoundNumber = RoundNumber,
            PassDirection = CurrentPassDirection,
            HasPassed = player.HasPassed,
            CurrentTrick = CurrentTrick.ToList(),
            TotalScore = player.TotalScore,
            RoundScore = player.RoundScore,
            HeartsAreBroken = HeartsAreBroken,
            IsMyTurn = Phase == GamePhase.Playing && CurrentPlayer.Id == player.Id
        };
    }

    public override async Task StartAsync()
    {
        foreach (var player in Players)
        {
            await GameStarted.InvokeOrDefault(player.Id, () => new GameStartedNotification
            {
                GameId = Id,
                PlayerViewOfGame = GetPlayerViewOfGame(player)
            });
        }

        if (CurrentPassDirection == PassDirection.None)
        {
            await StartPlayingPhaseAsync();
        }
        else
        {
            await PassingPhaseStarted.InvokeOrDefault(() => new PassingPhaseStartedNotification
            {
                PassDirection = CurrentPassDirection
            });

            foreach (var player in Players)
            {
                await ItsYourTurn.InvokeOrDefault(player.Id, () => new ItsYourTurnNotification
                {
                    PlayerViewOfGame = GetPlayerViewOfGame(player)
                });
            }
        }
    }
}

public enum GamePhase
{
    Passing,
    Playing
}
