using Deckster.Core.Games.CardsAgainstHumanity;
using Deckster.Games.CardsAgainstHumanity;
using Deckster.Server.Games.CardsAgainstHumanity;
using NUnit.Framework;

namespace Deckster.UnitTests.Games.CardsAgainstHumanity;

public class CardsAgainstHumanityGameTest
{
    [Test]
    public void CurrentCzar()
    {
        var game = CreateGame();
        Assert.That(game.CurrentCzar, Is.SameAs(game.Players.First()));
    }

    [Test]
    public async Task Czar_CannotPlayWhiteCards()
    {
        var game = CreateGame();

        var response =await game.PlayWhiteCards(new PlayWhiteCardsRequest
        {
            WhiteCards = []
        });
        
        Asserts.Fail(response, "The Czar cannot put white cards.");
    }

    [Test]
    public async Task Czar_CanPickFunniestCards()
    {
        var game = CreateGame();

        foreach (var player in game.CurrentOpponents())
        {
            await game.PlayWhiteCards(new PlayWhiteCardsRequest
            {
                PlayerId = player.Id,
                WhiteCards = player.WhiteCards.Take(game.BlackCard.BlankCount).ToArray()
            });
        }
        
        var response = await game.PickFunniestCards(new PickFunniestCardsRequest
        {
            BlackCard = game.BlackCard,
            PlayerId = game.CurrentCzar.Id,
            FunniestCards = game.Players[1].PlayedCards
        });
        
        Asserts.Success(response);
        
        Assert.That(game.Players.All(p => p.PlayedCards.Count == 0));
        Assert.That(game.Players.All(p => p.WhiteCards.Count == 10));
        Assert.That(game.CurrentCzar, Is.SameAs(game.Players[1]));
    }

    [Test]
    public async Task Player_CannotPickFunniestCards()
    {
        var game = CreateGame();
        foreach (var player in game.CurrentOpponents())
        {
            var r = await game.PickFunniestCards(new PickFunniestCardsRequest
            {
                BlackCard = game.BlackCard,
                PlayerId = player.Id,
                FunniestCards = []
            });
            Asserts.Fail(r, "You are not the Czar.");
        }
    }
    
    private static CardsAgainstHumanityGame CreateGame()
    {
        var game = CardsAgainstHumanityGame.Instantiate(new CardsAgainstHumanityCreatedEvent
        {
            BlackCards = CardsAgainstHumanityResources.BlackCards.ToList(),
            WhiteCards = CardsAgainstHumanityResources.WhiteCards.ToList(),
            Players = Some.FourPlayers(),
            Name = Some.Name,
            InitialSeed = 0
        });

        game.CurrentCzarIndex = 0;
        return game;
    }
}