using Deckster.McpServer.Tools;
using FluentAssertions;
using System.Reflection;
using ModelContextProtocol.Server;

namespace Deckster.McpServer.Tests.Tools;

[TestFixture]
public class DecksterGameToolsTests
{
    [Test]
    public async Task ListAvailableGames_ReturnsListOfGames()
    {
        // Arrange
        var tools = new DecksterGameTools();

        // Act
        var result = await tools.ListAvailableGames();

        // Assert
        result.Should().Contain("CrazyEights");
    }

    [Test]
    public void ListAvailableGames_HasMcpToolAttribute()
    {
        // Arrange
        var method = typeof(DecksterGameTools).GetMethod(nameof(DecksterGameTools.ListAvailableGames));

        // Act
        var attribute = method?.GetCustomAttribute<McpServerToolAttribute>();

        // Assert
        attribute.Should().NotBeNull("the method should be marked as an MCP tool");
    }

    [Test]
    public void ListAvailableGames_HasDescriptionAttribute()
    {
        // Arrange
        var method = typeof(DecksterGameTools).GetMethod(nameof(DecksterGameTools.ListAvailableGames));

        // Act
        var attribute = method?.GetCustomAttribute<System.ComponentModel.DescriptionAttribute>();

        // Assert
        attribute.Should().NotBeNull("the method should have a description");
        attribute?.Description.Should().NotBeNullOrEmpty();
    }

    [Test]
    public void DecksterGameTools_HasMcpToolTypeAttribute()
    {
        // Arrange & Act
        var attribute = typeof(DecksterGameTools).GetCustomAttribute<McpServerToolTypeAttribute>();

        // Assert
        attribute.Should().NotBeNull("the class should be marked as an MCP tool type");
    }

    [Test]
    public void CreateGameAsync_HasMcpToolAttribute()
    {
        // Arrange
        var method = typeof(DecksterGameTools).GetMethod(nameof(DecksterGameTools.CreateGameAsync));

        // Act
        var attribute = method?.GetCustomAttribute<McpServerToolAttribute>();

        // Assert
        attribute.Should().NotBeNull("the method should be marked as an MCP tool");
    }

    [Test]
    public void CreateGameAsync_HasDescriptionAttribute()
    {
        // Arrange
        var method = typeof(DecksterGameTools).GetMethod(nameof(DecksterGameTools.CreateGameAsync));

        // Act
        var attribute = method?.GetCustomAttribute<System.ComponentModel.DescriptionAttribute>();

        // Assert
        attribute.Should().NotBeNull("the method should have a description");
        attribute?.Description.Should().Contain("game");
    }

    [Test]
    public void AddBotAsync_HasMcpToolAttribute()
    {
        // Arrange
        var method = typeof(DecksterGameTools).GetMethod(nameof(DecksterGameTools.AddBotAsync));

        // Act
        var attribute = method?.GetCustomAttribute<McpServerToolAttribute>();

        // Assert
        attribute.Should().NotBeNull("the method should be marked as an MCP tool");
    }

    [Test]
    public void AddBotAsync_HasDescriptionAttribute()
    {
        // Arrange
        var method = typeof(DecksterGameTools).GetMethod(nameof(DecksterGameTools.AddBotAsync));

        // Act
        var attribute = method?.GetCustomAttribute<System.ComponentModel.DescriptionAttribute>();

        // Assert
        attribute.Should().NotBeNull("the method should have a description");
        attribute?.Description.Should().Contain("bot");
    }

    [Test]
    public void StartGameAsync_HasMcpToolAttribute()
    {
        // Arrange
        var method = typeof(DecksterGameTools).GetMethod(nameof(DecksterGameTools.StartGameAsync));

        // Act
        var attribute = method?.GetCustomAttribute<McpServerToolAttribute>();

        // Assert
        attribute.Should().NotBeNull("the method should be marked as an MCP tool");
    }

    [Test]
    public void StartGameAsync_HasDescriptionAttribute()
    {
        // Arrange
        var method = typeof(DecksterGameTools).GetMethod(nameof(DecksterGameTools.StartGameAsync));

        // Act
        var attribute = method?.GetCustomAttribute<System.ComponentModel.DescriptionAttribute>();

        // Assert
        attribute.Should().NotBeNull("the method should have a description");
        attribute?.Description.Should().Contain("Start");
    }

    [Test]
    public void GetPreviousGamesAsync_HasMcpToolAttribute()
    {
        // Arrange
        var method = typeof(DecksterGameTools).GetMethod(nameof(DecksterGameTools.GetPreviousGamesAsync));

        // Act
        var attribute = method?.GetCustomAttribute<McpServerToolAttribute>();

        // Assert
        attribute.Should().NotBeNull("the method should be marked as an MCP tool");
    }

    [Test]
    public void GetPreviousGamesAsync_HasDescriptionAttribute()
    {
        // Arrange
        var method = typeof(DecksterGameTools).GetMethod(nameof(DecksterGameTools.GetPreviousGamesAsync));

        // Act
        var attribute = method?.GetCustomAttribute<System.ComponentModel.DescriptionAttribute>();

        // Assert
        attribute.Should().NotBeNull("the method should have a description");
        attribute?.Description.Should().Contain("previous");
    }

    [Test]
    public void GetActiveGamesAsync_HasMcpToolAttribute()
    {
        // Arrange
        var method = typeof(DecksterGameTools).GetMethod(nameof(DecksterGameTools.GetActiveGamesAsync));

        // Act
        var attribute = method?.GetCustomAttribute<McpServerToolAttribute>();

        // Assert
        attribute.Should().NotBeNull("the method should be marked as an MCP tool");
    }

    [Test]
    public void GetActiveGamesAsync_HasDescriptionAttribute()
    {
        // Arrange
        var method = typeof(DecksterGameTools).GetMethod(nameof(DecksterGameTools.GetActiveGamesAsync));

        // Act
        var attribute = method?.GetCustomAttribute<System.ComponentModel.DescriptionAttribute>();

        // Assert
        attribute.Should().NotBeNull("the method should have a description");
        attribute?.Description.Should().Contain("active");
    }

    [Test]
    public void GetGameStateAsync_HasMcpToolAttribute()
    {
        // Arrange
        var method = typeof(DecksterGameTools).GetMethod(nameof(DecksterGameTools.GetGameStateAsync));

        // Act
        var attribute = method?.GetCustomAttribute<McpServerToolAttribute>();

        // Assert
        attribute.Should().NotBeNull("the method should be marked as an MCP tool");
    }

    [Test]
    public void GetGameStateAsync_HasDescriptionAttribute()
    {
        // Arrange
        var method = typeof(DecksterGameTools).GetMethod(nameof(DecksterGameTools.GetGameStateAsync));

        // Act
        var attribute = method?.GetCustomAttribute<System.ComponentModel.DescriptionAttribute>();

        // Assert
        attribute.Should().NotBeNull("the method should have a description");
        attribute?.Description.Should().Contain("state");
    }

    [Test]
    public void DeleteGameAsync_HasMcpToolAttribute()
    {
        // Arrange
        var method = typeof(DecksterGameTools).GetMethod(nameof(DecksterGameTools.DeleteGameAsync));

        // Act
        var attribute = method?.GetCustomAttribute<McpServerToolAttribute>();

        // Assert
        attribute.Should().NotBeNull("the method should be marked as an MCP tool");
    }

    [Test]
    public void DeleteGameAsync_HasDescriptionAttribute()
    {
        // Arrange
        var method = typeof(DecksterGameTools).GetMethod(nameof(DecksterGameTools.DeleteGameAsync));

        // Act
        var attribute = method?.GetCustomAttribute<System.ComponentModel.DescriptionAttribute>();

        // Assert
        attribute.Should().NotBeNull("the method should have a description");
        attribute?.Description.Should().ContainEquivalentOf("delete");
    }

    [Test]
    public void GetGameOverviewAsync_HasMcpToolAttribute()
    {
        // Arrange
        var method = typeof(DecksterGameTools).GetMethod(nameof(DecksterGameTools.GetGameOverviewAsync));

        // Act
        var attribute = method?.GetCustomAttribute<McpServerToolAttribute>();

        // Assert
        attribute.Should().NotBeNull("the method should be marked as an MCP tool");
    }

    [Test]
    public void GetGameOverviewAsync_HasDescriptionAttribute()
    {
        // Arrange
        var method = typeof(DecksterGameTools).GetMethod(nameof(DecksterGameTools.GetGameOverviewAsync));

        // Act
        var attribute = method?.GetCustomAttribute<System.ComponentModel.DescriptionAttribute>();

        // Assert
        attribute.Should().NotBeNull("the method should have a description");
        attribute?.Description.Should().ContainAny("overview", "Overview");
    }

    [Test]
    public void GetHistoricalGameAsync_HasMcpToolAttribute()
    {
        // Arrange
        var method = typeof(DecksterGameTools).GetMethod(nameof(DecksterGameTools.GetHistoricalGameAsync));

        // Act
        var attribute = method?.GetCustomAttribute<McpServerToolAttribute>();

        // Assert
        attribute.Should().NotBeNull("the method should be marked as an MCP tool");
    }

    [Test]
    public void GetHistoricalGameAsync_HasDescriptionAttribute()
    {
        // Arrange
        var method = typeof(DecksterGameTools).GetMethod(nameof(DecksterGameTools.GetHistoricalGameAsync));

        // Act
        var attribute = method?.GetCustomAttribute<System.ComponentModel.DescriptionAttribute>();

        // Assert
        attribute.Should().NotBeNull("the method should have a description");
        attribute?.Description.Should().ContainAny("historical", "Historical");
    }

    [Test]
    public void GetHistoricalGameVersionAsync_HasMcpToolAttribute()
    {
        // Arrange
        var method = typeof(DecksterGameTools).GetMethod(nameof(DecksterGameTools.GetHistoricalGameVersionAsync));

        // Act
        var attribute = method?.GetCustomAttribute<McpServerToolAttribute>();

        // Assert
        attribute.Should().NotBeNull("the method should be marked as an MCP tool");
    }

    [Test]
    public void GetHistoricalGameVersionAsync_HasDescriptionAttribute()
    {
        // Arrange
        var method = typeof(DecksterGameTools).GetMethod(nameof(DecksterGameTools.GetHistoricalGameVersionAsync));

        // Act
        var attribute = method?.GetCustomAttribute<System.ComponentModel.DescriptionAttribute>();

        // Assert
        attribute.Should().NotBeNull("the method should have a description");
        attribute?.Description.Should().ContainAny("version", "Version");
    }

    [Test]
    public void GetGameMetadataAsync_HasMcpToolAttribute()
    {
        // Arrange
        var method = typeof(DecksterGameTools).GetMethod(nameof(DecksterGameTools.GetGameMetadataAsync));

        // Act
        var attribute = method?.GetCustomAttribute<McpServerToolAttribute>();

        // Assert
        attribute.Should().NotBeNull("the method should be marked as an MCP tool");
    }

    [Test]
    public void GetGameMetadataAsync_HasDescriptionAttribute()
    {
        // Arrange
        var method = typeof(DecksterGameTools).GetMethod(nameof(DecksterGameTools.GetGameMetadataAsync));

        // Act
        var attribute = method?.GetCustomAttribute<System.ComponentModel.DescriptionAttribute>();

        // Assert
        attribute.Should().NotBeNull("the method should have a description");
        attribute?.Description.Should().ContainAny("metadata", "Metadata");
    }

    [Test]
    public void GetGameDescriptionAsync_HasMcpToolAttribute()
    {
        // Arrange
        var method = typeof(DecksterGameTools).GetMethod(nameof(DecksterGameTools.GetGameDescriptionAsync));

        // Act
        var attribute = method?.GetCustomAttribute<McpServerToolAttribute>();

        // Assert
        attribute.Should().NotBeNull("the method should be marked as an MCP tool");
    }

    [Test]
    public void GetGameDescriptionAsync_HasDescriptionAttribute()
    {
        // Arrange
        var method = typeof(DecksterGameTools).GetMethod(nameof(DecksterGameTools.GetGameDescriptionAsync));

        // Act
        var attribute = method?.GetCustomAttribute<System.ComponentModel.DescriptionAttribute>();

        // Assert
        attribute.Should().NotBeNull("the method should have a description");
        attribute?.Description.Should().ContainAny("description", "Description");
    }

    [Test]
    public void GetCurrentUserAsync_HasMcpToolAttribute()
    {
        // Arrange
        var method = typeof(DecksterGameTools).GetMethod(nameof(DecksterGameTools.GetCurrentUserAsync));

        // Act
        var attribute = method?.GetCustomAttribute<McpServerToolAttribute>();

        // Assert
        attribute.Should().NotBeNull("the method should be marked as an MCP tool");
    }

    [Test]
    public void GetCurrentUserAsync_HasDescriptionAttribute()
    {
        // Arrange
        var method = typeof(DecksterGameTools).GetMethod(nameof(DecksterGameTools.GetCurrentUserAsync));

        // Act
        var attribute = method?.GetCustomAttribute<System.ComponentModel.DescriptionAttribute>();

        // Assert
        attribute.Should().NotBeNull("the method should have a description");
        attribute?.Description.Should().ContainAny("user", "User");
    }

    [Test]
    public void GetMessageMetadataAsync_HasMcpToolAttribute()
    {
        // Arrange
        var method = typeof(DecksterGameTools).GetMethod(nameof(DecksterGameTools.GetMessageMetadataAsync));

        // Act
        var attribute = method?.GetCustomAttribute<McpServerToolAttribute>();

        // Assert
        attribute.Should().NotBeNull("the method should be marked as an MCP tool");
    }

    [Test]
    public void GetMessageMetadataAsync_HasDescriptionAttribute()
    {
        // Arrange
        var method = typeof(DecksterGameTools).GetMethod(nameof(DecksterGameTools.GetMessageMetadataAsync));

        // Act
        var attribute = method?.GetCustomAttribute<System.ComponentModel.DescriptionAttribute>();

        // Assert
        attribute.Should().NotBeNull("the method should have a description");
        attribute?.Description.Should().ContainAny("message", "Message");
    }
}
