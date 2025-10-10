using Deckster.Client.Games.ChatRoom;
using Deckster.Core.Games.ChatRoom;

namespace Deckster.Modules.ChatRoom.Bots;

public class TronderBot
{
    private readonly ChatRoomClient _client;
    private static readonly string[] Phrases = ReadEmbedded("phrases.txt");

    public TronderBot(ChatRoomClient client)
    {
        _client = client;
        client.PlayerSaid += PlayerSaid;
        client.Disconnected += _ => { };
    }

    private async void PlayerSaid(ChatNotification notification)
    {
        if (Random.Shared.Next(0, 100) > 50)
        {
            await _client.ChatAsync(RandomPhrase());
        }
    }

    private static string RandomPhrase()
    {
        var index = Random.Shared.Next(0, Phrases.Length);
        return Phrases[index];
    }

    private static string[] ReadEmbedded(string filename)
    {
        var assembly = typeof(TronderBot).Assembly;
        var name = assembly.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith(filename, StringComparison.OrdinalIgnoreCase));
        if (name == null)
        {
            throw new InvalidOperationException($"Embedded resource '{filename}' not found");
        }

        using var stream = assembly.GetManifestResourceStream(name) ?? throw new InvalidOperationException($"Embedded resource '{filename}' missing stream");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
    }
}
