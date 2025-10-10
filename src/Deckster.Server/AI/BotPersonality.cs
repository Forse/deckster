namespace Deckster.Server.AI;

/// <summary>
/// Bot personality with name and play style
/// </summary>
public record BotPersonality(string Name, PlayStyle Style, string Description);

/// <summary>
/// Predefined bot personalities with colorful names
/// </summary>
public static class BotPersonalities
{
    private static readonly List<BotPersonality> _personalities = new()
    {
        // Tight Aggressive (The Sharks)
        new("Kenny 'The Shark' Larsen", PlayStyle.TightAggressive,
            "A calculated player who only enters pots with strong hands but plays them aggressively."),

        new("Ola 'Ice Cold' Nordmann", PlayStyle.TightAggressive,
            "Patient and disciplined, waiting for premium hands to strike."),

        new("Siv 'The Sniper' Jensen", PlayStyle.TightAggressive,
            "Picks her spots carefully and goes for the kill when opportunity arises."),

        // Tight Passive (The Rocks)
        new("Kurt 'The Rock' Nilsen", PlayStyle.TightPassive,
            "Only plays the nuts and rarely bets aggressively. Hard to read but predictable."),

        new("Kari 'Nana' Traa", PlayStyle.TightPassive,
            "Conservative player who waits for premium hands and lets others do the betting."),

        // Loose Aggressive (The Maniacs)
        new("Petter 'Chaos' Solberg", PlayStyle.LooseAggressive,
            "Plays almost every hand with maximum aggression. Unpredictable and dangerous."),

        new("Tutta Daskensvans", PlayStyle.LooseAggressive,
            "Loves action and isn't afraid to gamble. Keeps opponents guessing."),

        new("Are 'Mad Dog' N Dal", PlayStyle.LooseAggressive,
            "Aggressive player who bets and raises relentlessly. Puts constant pressure on opponents."),

        // Loose Passive (The Fish)
        new("Per 'The Tourist' Hansen", PlayStyle.LoosePassive,
            "Calls everything, folds nothing. Plays for fun and sees every flop."),

        new("Berit 'Bingo' Berg", PlayStyle.LoosePassive,
            "Hopes to hit lucky cards and calls down with marginal hands."),

        // Balanced
        new("Magnus 'The Professor' Carlsen", PlayStyle.Balanced,
            "A well-rounded player who adapts strategy based on the situation."),

        new("Marit 'Steady' Bjørgen", PlayStyle.Balanced,
            "Solid fundamentals with the ability to shift gears when needed."),
    };

    private static int _lastUsedIndex = -1;

    /// <summary>
    /// Get a random bot personality (cycles through all personalities)
    /// </summary>
    public static BotPersonality GetNext()
    {
        _lastUsedIndex = (_lastUsedIndex + 1) % _personalities.Count;
        return _personalities[_lastUsedIndex];
    }

    /// <summary>
    /// Get a specific personality by play style
    /// </summary>
    public static BotPersonality GetByStyle(PlayStyle style)
    {
        var matching = _personalities.Where(p => p.Style == style).ToList();
        if (!matching.Any())
            return GetNext();

        var random = new Random();
        return matching[random.Next(matching.Count)];
    }

    /// <summary>
    /// Get a random personality
    /// </summary>
    public static BotPersonality GetRandom()
    {
        var random = new Random();
        return _personalities[random.Next(_personalities.Count)];
    }

    /// <summary>
    /// Get all available personalities
    /// </summary>
    public static IReadOnlyList<BotPersonality> GetAll() => _personalities.AsReadOnly();
}
