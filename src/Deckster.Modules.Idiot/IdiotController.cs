using Deckster.Games.Idiot;
using Deckster.Server.Controllers;
using Deckster.Server.Data;
using Deckster.Server.Games;
using Microsoft.AspNetCore.Mvc;

namespace Deckster.Modules.Idiot;

[Route("idiot")]
public class IdiotController(GameHostRegistry hostRegistry, IRepo repo)
    : GameController<IdiotGameHost, IdiotGame>(hostRegistry, repo);
