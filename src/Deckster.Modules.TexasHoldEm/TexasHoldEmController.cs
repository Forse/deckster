using Deckster.Games.TexasHoldEm;
using Deckster.Server.Controllers;
using Deckster.Server.Data;
using Deckster.Server.Games;
using Microsoft.AspNetCore.Mvc;

namespace Deckster.Modules.TexasHoldEm;

[Route("texasholdem")]
public class TexasHoldEmController(GameHostRegistry hostRegistry, IRepo repo)
    : GameController<TexasHoldEmGameHost, TexasHoldEmGame>(hostRegistry, repo);
