using Deckster.Games.Yaniv;
using Deckster.Server.Controllers;
using Deckster.Server.Data;
using Deckster.Server.Games;
using Microsoft.AspNetCore.Mvc;

namespace Deckster.Modules.Yaniv;

[Route("yaniv")]
public class YanivController(GameHostRegistry hostRegistry, IRepo repo)
    : GameController<YanivGameHost, YanivGame>(hostRegistry, repo);
