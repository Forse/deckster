# Deckster MCP Server

A Model Context Protocol (MCP) server that enables AI coding assistants like Claude Code, GitHub Copilot, and Cursor to interact with the Deckster card game platform.

## Overview

The Deckster MCP Server provides programmatic access to the Deckster card game platform through the Model Context Protocol. This allows AI assistants to:

- 🎴 Browse available card games
- 🎮 Create and manage game sessions
- 🤖 Add AI players to games
- ▶️ Control game flow
- 🎯 Automate testing of multiplayer games

## Features

### Game Management
- List all available card games (CrazyEights, Bullshit, Idiot, Uno, Yaniv, Gabong, TexasHoldEm)
- Create new game sessions with custom names
- Add AI bot players with configurable difficulty
- Start, pause, and manage game state

### Supported Games
- **CrazyEights** - Fully implemented with complete API support
- **Other games** - Listed with basic support (implementation in progress)

## Requirements

- **.NET 9.0 SDK** or higher
- **Deckster Server** running (default: http://localhost:13992)
- Valid Deckster account credentials
- MCP-compatible client (Claude Code, GitHub Copilot, Cursor)

## Installation

### For Claude Code

Install using the Claude Code CLI:

```bash
# Coming soon - package publication pending
claude mcp add deckster dotnet run --project /path/to/Deckster.McpServer.csproj
```

### Manual Installation

1. **Build the MCP Server**
```bash
cd src/Deckster.McpServer
dotnet build
```

2. **Configure your MCP client**

Add to your MCP configuration:

```json
{
  "mcpServers": {
    "deckster": {
      "command": "dotnet",
      "args": [
        "run",
        "--project",
        "/absolute/path/to/deckster/src/Deckster.McpServer/Deckster.McpServer.csproj"
      ],
      "env": {
        "DECKSTER_SERVER_URL": "http://localhost:13992",
        "DECKSTER_USERNAME": "your-username",
        "DECKSTER_PASSWORD": "your-password"
      }
    }
  }
}
```

### For GitHub Copilot / Cursor

Configure as an external tool or extension following your IDE's MCP integration guidelines.

## Usage with AI Assistants

### Claude Code
Once configured, you can use natural language commands:

```
"What card games are available on Deckster?"
"Create a CrazyEights game called 'test-game' with 3 bots and start it"
"Set up automated testing for my card game implementation"
```

### GitHub Copilot
Use inline comments to trigger Copilot suggestions:

```csharp
// Use Deckster MCP to create a new CrazyEights game with 2 bots
// Use Deckster MCP to list all available games
```

### Cursor
Ask Cursor to interact with your Deckster server for testing and development:

```
"Help me test my new card game implementation by creating games and adding bots"
"Generate test scenarios using the Deckster MCP server"
```

## MCP Tools

### Available Tools

| Tool | Description | Parameters |
|------|-------------|------------|
| `ListAvailableGames` | Lists all available card games | None |
| `CreateGameAsync` | Creates a new game session | `gameType`, `gameName` |
| `AddBotAsync` | Adds an AI bot to a game | `gameType`, `gameId` |
| `StartGameAsync` | Starts a game session | `gameType`, `gameId` |

### Tool Categories

#### Game Discovery
- `ListAvailableGames` - Discover what games are available on the server

#### Game Management
- `CreateGameAsync` - Initialize new game sessions
- `AddBotAsync` - Populate games with AI players
- `StartGameAsync` - Begin gameplay

#### Coming Soon
- `GetGameState` - Retrieve current game state
- `MakeMove` - Execute player actions
- `GetGameHistory` - Access game logs
- `ConfigureBot` - Adjust AI difficulty settings

## Configuration

### Environment Variables

| Variable | Default | Description |
|----------|---------|-------------|
| `DECKSTER_SERVER_URL` | `http://localhost:13992` | URL of your Deckster server |
| `DECKSTER_USERNAME` | (required) | Your Deckster username |
| `DECKSTER_PASSWORD` | (required) | Your Deckster password |

### Advanced Configuration

You can also configure the server for different scenarios:

```json
{
  "mcpServers": {
    "deckster-local": {
      "command": "dotnet",
      "args": ["run", "--project", "/path/to/Deckster.McpServer.csproj"],
      "env": {
        "DECKSTER_SERVER_URL": "http://localhost:13992",
        "DECKSTER_USERNAME": "test-user",
        "DECKSTER_PASSWORD": "test-pass"
      }
    },
    "deckster-remote": {
      "command": "dotnet",
      "args": ["run", "--project", "/path/to/Deckster.McpServer.csproj"],
      "env": {
        "DECKSTER_SERVER_URL": "https://deckster.example.com",
        "DECKSTER_USERNAME": "prod-user",
        "DECKSTER_PASSWORD": "prod-pass"
      }
    }
  }
}
```

## Development

### Running Tests

```bash
cd src/Deckster.McpServer.Tests
dotnet test
```

### Project Structure

```
src/Deckster.McpServer/
├── Program.cs                  # Entry point and MCP server setup
├── Configuration/               # Configuration models
│   └── DecksterConfiguration.cs
├── Tools/                       # MCP tool implementations
│   └── DecksterGameTools.cs
├── Wrappers/                    # Deckster client wrapper
│   └── DecksterClientWrapper.cs
└── README.md                    # This file
```

### Adding New Games

To add support for more games:

1. Implement the game-specific client in `Deckster.Client/Games/{GameName}/`
2. Add corresponding methods in `DecksterClientWrapper`
3. Update the `DecksterGameTools` with new MCP tool methods
4. Add tests in `Deckster.McpServer.Tests`

## Troubleshooting

### MCP client can't see the Deckster tools

1. **Configuration Issues**
   - Verify the configuration file is valid JSON (no trailing commas)
   - Check the absolute path to the project is correct
   - For Claude Code: Restart the application completely
   - For VS Code/Copilot: Reload the window

2. **Connection Errors**
   ```bash
   # Verify Deckster server is running
   curl http://localhost:13992

   # Test with correct credentials
   dotnet run -- --test-connection
   ```

3. **Authentication Failures**
   - Credentials are case-sensitive
   - Check for special characters that need escaping in JSON
   - Verify account exists on Deckster server

### Build Errors

```bash
# Verify .NET version
dotnet --version  # Should be 9.0+

# Clean rebuild
dotnet clean
dotnet restore
dotnet build

# If packages fail to restore
dotnet nuget locals all --clear
```

### Runtime Issues

1. **Port conflicts**: Ensure port 13992 is not in use by another service
2. **Firewall**: Allow localhost connections
3. **Permissions**: Ensure read/write access to project directory

## Security Considerations

The MCP server requires credentials to access your Deckster server. These credentials are:
- Stored in your local MCP configuration
- Never transmitted outside of localhost connections
- Used only for authenticated API calls to your Deckster server

**Best Practices:**
- Use dedicated MCP accounts with limited permissions
- Rotate credentials regularly
- Never commit configuration files with credentials to version control

## License

Part of the Deckster platform. See main repository for license details.

## Contributing

We welcome contributions! Areas where you can help:

1. **Add More Games** - Implement MCP tools for Bullshit, Idiot, Uno, etc.
2. **Enhance Tools** - Add game state queries, move execution, statistics
3. **Improve Testing** - Expand test coverage for edge cases
4. **Documentation** - Add examples and use cases

See the main Deckster repository for contribution guidelines.

## Resources

- [Model Context Protocol Specification](https://github.com/modelcontextprotocol/specification)
- [Deckster Main Repository](https://github.com/yourusername/deckster)
- [MCP Server Examples](https://github.com/modelcontextprotocol/servers)

## Support

For issues or questions:
- Open an issue in this repository
- Check existing [documentation](../../docs/)
- Contact the Deckster team

---

**Current Status**: MVP implementation with CrazyEights support. Actively expanding to support all Deckster games.