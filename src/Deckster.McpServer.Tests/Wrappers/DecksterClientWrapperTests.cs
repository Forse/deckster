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
        var action = () => new DecksterClientWrapper(null!);

        // Assert
        action.Should().Throw<ArgumentNullException>()
            .WithParameterName("client");
    }

    [Test]
    public void Constructor_ValidClient_CreatesInstance()
    {
        // Arrange
        var client = new DecksterClient("http://localhost:13992", "test-token");

        // Act
        var wrapper = new DecksterClientWrapper(client);

        // Assert
        wrapper.Should().NotBeNull();
    }
}
