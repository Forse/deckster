using Deckster.Games.BigTwo;
using Deckster.Server.Data;
using Deckster.Server.Games;
using Deckster.Server.Games.BigTwo;
using Microsoft.AspNetCore.Mvc;

namespace Deckster.Server.Controllers;

[Route("bigtwo")]
public class BigTwoController(GameHostRegistry hostRegistry, IRepo repo)
    : GameController<BigTwoGameHost, BigTwoGame>(hostRegistry, repo);
