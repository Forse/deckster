using Deckster.McpServer.Tools;
using FluentAssertions;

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
}
