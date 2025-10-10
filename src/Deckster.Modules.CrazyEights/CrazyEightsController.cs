using Deckster.Games.CrazyEights;
using Deckster.Server.Controllers;
using Deckster.Server.Data;
using Deckster.Server.Games;
using Microsoft.AspNetCore.Mvc;

namespace Deckster.Modules.CrazyEights;

[Route("crazyeights")]
public class CrazyEightsController(GameHostRegistry hostRegistry, IRepo repo)
    : GameController<CrazyEightsGameHost, CrazyEightsGame>(hostRegistry, repo);
