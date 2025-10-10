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
}
