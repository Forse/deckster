using Deckster.Games.TruthOrTrump;
using Deckster.Server.Data;
using Deckster.Server.Games;
using Deckster.Server.Games.TruthOrTrump;
using Microsoft.AspNetCore.Mvc;

namespace Deckster.Server.Controllers
{
    [Route("truthortrump")]
    public class TruthOrTrumpController(GameHostRegistry hostRegistry, IRepo repo) 
        : GameController<TruthOrTrumpGameHost, TruthOrTrumpGame>(hostRegistry, repo);
}
