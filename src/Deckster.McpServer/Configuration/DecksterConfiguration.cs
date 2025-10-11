namespace Deckster.McpServer.Configuration;

public class DecksterConfiguration
{
    public string ServerUrl { get; set; } = "http://localhost:13992";
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;

    public static DecksterConfiguration FromEnvironment()
    {
        return new DecksterConfiguration
        {
            ServerUrl = Environment.GetEnvironmentVariable("DECKSTER_SERVER_URL") ?? "http://localhost:13992",
            Username = Environment.GetEnvironmentVariable("DECKSTER_USERNAME") ?? string.Empty,
            Password = Environment.GetEnvironmentVariable("DECKSTER_PASSWORD") ?? string.Empty
        };
    }
}
