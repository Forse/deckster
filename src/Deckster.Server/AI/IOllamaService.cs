namespace Deckster.Server.AI;

/// <summary>
/// Service for interacting with Ollama local LLM
/// </summary>
public interface IOllamaService
{
    /// <summary>
    /// Generate a response from the LLM
    /// </summary>
    Task<string> GenerateAsync(string prompt, string model = "llama3.2:1b", CancellationToken cancellationToken = default);

    /// <summary>
    /// Check if Ollama is available
    /// </summary>
    Task<bool> IsAvailableAsync();
}
