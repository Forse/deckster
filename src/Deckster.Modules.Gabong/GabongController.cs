using Deckster.Games.Gabong;
using Deckster.Server.Controllers;
using Deckster.Server.Data;
using Deckster.Server.Games;
using Microsoft.AspNetCore.Mvc;

namespace Deckster.Modules.Gabong;

[Route("gabong")]
public class GabongController(GameHostRegistry hostRegistry, IRepo repo)
    : GameController<GabongGameHost, GabongGame>(hostRegistry, repo);
