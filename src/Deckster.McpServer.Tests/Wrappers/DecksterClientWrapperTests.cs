using Deckster.Client;
using Deckster.McpServer.Wrappers;
using FluentAssertions;

namespace Deckster.McpServer.Tests.Wrappers;

[TestFixture]
public class DecksterClientWrapperTests
{
    [Test]
    public void Constructor_NullClient_ThrowsArgumentNullException()
    {
        // Arrange & Act
        var action = () => new DecksterClientWrapper(null!, new HttpClient(), "http://localhost:13992");

        // Assert
        action.Should().Throw<ArgumentNullException>()
            .WithParameterName("client");
    }

    [Test]
    public void Constructor_ValidClient_CreatesInstance()
    {
        // Arrange
        var client = new DecksterClient("http://localhost:13992", "test-token");
        var httpClient = new HttpClient();

        // Act
        var wrapper = new DecksterClientWrapper(client, httpClient, "http://localhost:13992");

        // Assert
        wrapper.Should().NotBeNull();
    }

    [Test]
    public void CreateGameAsync_MethodExists()
    {
        // Arrange
        var method = typeof(DecksterClientWrapper).GetMethod(nameof(DecksterClientWrapper.CreateGameAsync));

        // Assert
        method.Should().NotBeNull("CreateGameAsync method should exist");
        method?.ReturnType.Should().Be(typeof(Task<string>), "should return Task<string>");
    }

    [Test]
    public void AddBotAsync_MethodExists()
    {
        // Arrange
        var method = typeof(DecksterClientWrapper).GetMethod(nameof(DecksterClientWrapper.AddBotAsync));

        // Assert
        method.Should().NotBeNull("AddBotAsync method should exist");
        method?.ReturnType.Should().Be(typeof(Task), "should return Task");
    }

    [Test]
    public void StartGameAsync_MethodExists()
    {
        // Arrange
        var method = typeof(DecksterClientWrapper).GetMethod(nameof(DecksterClientWrapper.StartGameAsync));

        // Assert
        method.Should().NotBeNull("StartGameAsync method should exist");
        method?.ReturnType.Should().Be(typeof(Task), "should return Task");
    }

    [Test]
    public void GetPreviousGamesAsync_MethodExists()
    {
        // Arrange
        var method = typeof(DecksterClientWrapper).GetMethod(nameof(DecksterClientWrapper.GetPreviousGamesAsync));

        // Assert
        method.Should().NotBeNull("GetPreviousGamesAsync method should exist");
        method?.ReturnType.Should().Be(typeof(Task<string>), "should return Task<string>");
    }
}
