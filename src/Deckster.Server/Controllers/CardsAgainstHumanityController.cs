using Deckster.Games.CardsAgainstHumanity;
using Deckster.Server.Data;
using Deckster.Server.Games;
using Deckster.Server.Games.CardsAgainstHumanity;
using Microsoft.AspNetCore.Mvc;

namespace Deckster.Server.Controllers;

[Route("cardsagainsthumanity")]
public class CardsAgainstHumanityController(GameHostRegistry hostRegistry, IRepo repo)
    : GameController<CardsAgainstHumanityGameHost, CardsAgainstHumanityGame>(hostRegistry, repo);