using Deckster.Core.Games.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Deckster.Games.TruthOrTrump
{
    public class TruthOrTrumpGameStartedEvent : GameCreatedEvent
    {
        public List<PlayerData> Players { get; init; } = [];
        public List<Card> Deck { get; init; } = [];
    }
}
