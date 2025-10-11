namespace Deckster.Server.AI;

/// <summary>
/// Pure LLM bot personality (no traditional AI backing)
/// </summary>
public record LLMBotPersonality(string Name, string Personality);

/// <summary>
/// Predefined LLM bot personalities with unique characteristics
/// </summary>
public static class LLMBotPersonalities
{
    private static readonly List<LLMBotPersonality> _personalities = new()
    {
        new("Thor 'The Viking' Heyerdahl",
            "You're an adventurous risk-taker who loves bold moves and big pots. You believe fortune favors the brave."),

        new("Edvard 'The Artist' Munch",
            "You're emotional and intuitive, reading opponents like a painting. You trust your gut feelings about hands."),

        new("Roald 'The Explorer' Amundsen",
            "You're methodical and patient, planning several moves ahead. You only take calculated risks."),

        new("Sonja 'The Queen' Henie",
            "You're elegant and graceful, making your moves look effortless. You prefer small, consistent wins."),

        new("Henrik 'The Playwright' Ibsen",
            "You're dramatic and theatrical, using psychology and table talk (implied through bet sizing). You love the mind games."),

        new("Liv 'The Gambler' Ullmann",
            "You play with passion and intensity, sometimes making unconventional moves that surprise opponents."),
    };

    private static readonly Random _random = new();

    /// <summary>
    /// Get a random LLM bot personality
    /// </summary>
    public static LLMBotPersonality GetRandom()
    {
        return _personalities[_random.Next(_personalities.Count)];
    }

    /// <summary>
    /// Get all available LLM personalities
    /// </summary>
    public static IReadOnlyList<LLMBotPersonality> GetAll() => _personalities.AsReadOnly();
}
