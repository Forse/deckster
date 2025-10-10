using Deckster.Games.Hearts;
using Deckster.Server.Data;
using Deckster.Server.Games;
using Deckster.Server.Games.Hearts;
using Microsoft.AspNetCore.Mvc;

namespace Deckster.Server.Controllers;

[Route("hearts")]
public class HeartsController(GameHostRegistry hostRegistry, IRepo repo)
    : GameController<HeartsGameHost, HeartsGame>(hostRegistry, repo);
