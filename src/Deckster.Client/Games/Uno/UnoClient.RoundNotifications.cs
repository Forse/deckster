using System;
using Deckster.Core.Games.Uno;
using Deckster.Core.Protocol;

namespace Deckster.Client.Games.Uno;

public partial class UnoClient
{
    public event Action<RoundStartedNotification>? RoundStarted;
    public event Action<RoundEndedNotification>? RoundEnded;

    partial void OnUnknownNotification(DecksterNotification notification)
    {
        switch (notification)
        {
            case RoundStartedNotification started:
                RoundStarted?.Invoke(started);
                break;
            case RoundEndedNotification ended:
                RoundEnded?.Invoke(ended);
                break;
        }
    }
}
