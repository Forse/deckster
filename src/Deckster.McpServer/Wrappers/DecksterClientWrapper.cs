using System.Net.Http.Json;
using System.Text.Json;
using Deckster.Client;
using Deckster.Client.Games.CrazyEights;
using Deckster.McpServer.Configuration;

namespace Deckster.McpServer.Wrappers;

public class DecksterClientWrapper
{
    private readonly DecksterClient _client;
    private readonly HttpClient _httpClient;
    private readonly string _baseUrl;

    public DecksterClientWrapper(DecksterClient client, HttpClient httpClient, string baseUrl)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _baseUrl = baseUrl ?? throw new ArgumentNullException(nameof(baseUrl));
    }

    public static async Task<DecksterClientWrapper> CreateAsync(DecksterConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var client = await DecksterClient.LogInOrRegisterAsync(
            configuration.ServerUrl,
            configuration.Username,
            configuration.Password);

        var httpClient = new HttpClient();

        return new DecksterClientWrapper(client, httpClient, configuration.ServerUrl);
    }

    public async Task<string> CreateGameAsync(string gameType, string gameName)
    {
        ArgumentNullException.ThrowIfNull(gameType);
        ArgumentNullException.ThrowIfNull(gameName);

        var gameInfo = gameType switch
        {
            "CrazyEights" => await _client.CrazyEights().CreateAsync(gameName),
            _ => throw new ArgumentException($"Unknown game type: {gameType}", nameof(gameType))
        };

        return gameInfo.Id;
    }

    public async Task AddBotAsync(string gameType, string gameId)
    {
        ArgumentNullException.ThrowIfNull(gameType);
        ArgumentNullException.ThrowIfNull(gameId);

        switch (gameType)
        {
            case "CrazyEights":
                await _client.CrazyEights().AddBotAsync(gameId);
                break;
            default:
                throw new ArgumentException($"Unknown game type: {gameType}", nameof(gameType));
        }
    }

    public async Task StartGameAsync(string gameType, string gameId)
    {
        ArgumentNullException.ThrowIfNull(gameType);
        ArgumentNullException.ThrowIfNull(gameId);

        switch (gameType)
        {
            case "CrazyEights":
                await _client.CrazyEights().StartGameAsync(gameId);
                break;
            default:
                throw new ArgumentException($"Unknown game type: {gameType}", nameof(gameType));
        }
    }

    public async Task<string> GetPreviousGamesAsync(string gameType)
    {
        ArgumentNullException.ThrowIfNull(gameType);

        var gameTypeLower = gameType.ToLowerInvariant();
        var url = $"{_baseUrl}/{gameTypeLower}/previousgames";

        var response = await _httpClient.GetAsync(url);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync();

        // Pretty-print JSON
        var jsonDoc = JsonDocument.Parse(json);
        return JsonSerializer.Serialize(jsonDoc, new JsonSerializerOptions { WriteIndented = true });
    }

    public async Task<string> GetActiveGamesAsync(string gameType)
    {
        ArgumentNullException.ThrowIfNull(gameType);

        var gameTypeLower = gameType.ToLowerInvariant();
        var url = $"{_baseUrl}/{gameTypeLower}/games";

        var response = await _httpClient.GetAsync(url);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync();

        // Pretty-print JSON
        var jsonDoc = JsonDocument.Parse(json);
        return JsonSerializer.Serialize(jsonDoc, new JsonSerializerOptions { WriteIndented = true });
    }

    public async Task<string> GetGameStateAsync(string gameType, string gameName)
    {
        ArgumentNullException.ThrowIfNull(gameType);
        ArgumentNullException.ThrowIfNull(gameName);

        var gameTypeLower = gameType.ToLowerInvariant();
        var url = $"{_baseUrl}/{gameTypeLower}/games/{gameName}";

        var response = await _httpClient.GetAsync(url);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync();

        // Pretty-print JSON
        var jsonDoc = JsonDocument.Parse(json);
        return JsonSerializer.Serialize(jsonDoc, new JsonSerializerOptions { WriteIndented = true });
    }

    public async Task DeleteGameAsync(string gameType, string gameName)
    {
        ArgumentNullException.ThrowIfNull(gameType);
        ArgumentNullException.ThrowIfNull(gameName);

        var gameTypeLower = gameType.ToLowerInvariant();
        var url = $"{_baseUrl}/{gameTypeLower}/games/{gameName}";

        var response = await _httpClient.DeleteAsync(url);
        response.EnsureSuccessStatusCode();
    }

    public async Task<string> GetGameOverviewAsync(string gameType)
    {
        ArgumentNullException.ThrowIfNull(gameType);

        var gameTypeLower = gameType.ToLowerInvariant();
        var url = $"{_baseUrl}/{gameTypeLower}";

        var response = await _httpClient.GetAsync(url);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync();

        // Pretty-print JSON
        var jsonDoc = JsonDocument.Parse(json);
        return JsonSerializer.Serialize(jsonDoc, new JsonSerializerOptions { WriteIndented = true });
    }

    public async Task<string> GetHistoricalGameAsync(string gameType, string gameId)
    {
        ArgumentNullException.ThrowIfNull(gameType);
        ArgumentNullException.ThrowIfNull(gameId);

        var gameTypeLower = gameType.ToLowerInvariant();
        var url = $"{_baseUrl}/{gameTypeLower}/previousgames/{gameId}";

        var response = await _httpClient.GetAsync(url);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync();

        // Pretty-print JSON
        var jsonDoc = JsonDocument.Parse(json);
        return JsonSerializer.Serialize(jsonDoc, new JsonSerializerOptions { WriteIndented = true });
    }

    public async Task<string> GetHistoricalGameVersionAsync(string gameType, string gameId, int version)
    {
        ArgumentNullException.ThrowIfNull(gameType);
        ArgumentNullException.ThrowIfNull(gameId);

        var gameTypeLower = gameType.ToLowerInvariant();
        var url = $"{_baseUrl}/{gameTypeLower}/previousgames/{gameId}/{version}";

        var response = await _httpClient.GetAsync(url);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync();

        // Pretty-print JSON
        var jsonDoc = JsonDocument.Parse(json);
        return JsonSerializer.Serialize(jsonDoc, new JsonSerializerOptions { WriteIndented = true });
    }

    public async Task<string> GetGameMetadataAsync(string gameType)
    {
        ArgumentNullException.ThrowIfNull(gameType);

        var gameTypeLower = gameType.ToLowerInvariant();
        var url = $"{_baseUrl}/{gameTypeLower}/metadata";

        var response = await _httpClient.GetAsync(url);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync();

        // Pretty-print JSON
        var jsonDoc = JsonDocument.Parse(json);
        return JsonSerializer.Serialize(jsonDoc, new JsonSerializerOptions { WriteIndented = true });
    }

    public async Task<string> GetGameDescriptionAsync(string gameType)
    {
        ArgumentNullException.ThrowIfNull(gameType);

        var gameTypeLower = gameType.ToLowerInvariant();
        var url = $"{_baseUrl}/{gameTypeLower}/description";

        var response = await _httpClient.GetAsync(url);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadAsStringAsync();
    }

    public async Task<string> GetCurrentUserAsync()
    {
        var url = $"{_baseUrl}/me";

        var response = await _httpClient.GetAsync(url);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync();

        // Pretty-print JSON
        var jsonDoc = JsonDocument.Parse(json);
        return JsonSerializer.Serialize(jsonDoc, new JsonSerializerOptions { WriteIndented = true });
    }

    public async Task<string> GetMessageMetadataAsync()
    {
        var url = $"{_baseUrl}/meta/messages";

        var response = await _httpClient.GetAsync(url);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync();

        // Pretty-print JSON
        var jsonDoc = JsonDocument.Parse(json);
        return JsonSerializer.Serialize(jsonDoc, new JsonSerializerOptions { WriteIndented = true });
    }
}
