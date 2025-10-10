using Deckster.Games.Uno;
using Deckster.Modules.Uno;
using Deckster.Server.Controllers;
using Deckster.Server.Data;
using Deckster.Server.Games;
using Microsoft.AspNetCore.Mvc;

namespace Deckster.Server.Controllers;

[Route("uno")]
public class UnoController(GameHostRegistry hostRegistry, IRepo repo)
    : GameController<UnoGameHost, UnoGame>(hostRegistry, repo);
