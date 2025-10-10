using Deckster.Games.Bullshit;
using Deckster.Server.Controllers;
using Deckster.Server.Data;
using Deckster.Server.Games;
using Microsoft.AspNetCore.Mvc;

namespace Deckster.Modules.Bullshit;

[Route("bullshit")]
public class BullshitController(GameHostRegistry hostRegistry, IRepo repo)
    : GameController<BullshitGameHost, BullshitGame>(hostRegistry, repo);
