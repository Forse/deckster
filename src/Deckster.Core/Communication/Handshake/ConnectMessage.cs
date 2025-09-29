using Deckster.Core.Games.Common;
using Deckster.Core.Protocol;

namespace Deckster.Core.Communication.Handshake;

public abstract class ConnectMessage : DecksterMessage;

public class HelloSuccessMessage : ConnectMessage
{
    public PlayerData Player { get; init; } = new();
    public Guid ConnectionId { get; init; }
}

public class ConnectSuccessMessage : ConnectMessage;

public class ConnectFailureMessage : ConnectMessage
{
    public string ErrorMessage { get; init; } = "";
}