# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

Deckster is a .NET 9 multiplayer card game server and client framework that uses WebSocket-based communication. The system supports multiple card games (UNO, Crazy Eights, Texas Hold'em, Bullshit, Idiot, Yaniv, Gabong) with code generation for client SDKs in C# and Kotlin.

## Build and Run Commands

### Server
```bash
# Run server (from root)
./server.sh                  # Just run
./server.sh --build          # Build then run
./server.sh --clean          # Clean, build, then run

# Or from src/Deckster.Server
dotnet run
```

### Sample Clients
```bash
# Each game has a launch script (from root):
./chatroom.sh [args]
./crazyeights.sh [args]
./bullshit.sh [args]
./idiot.sh [args]

# Or run directly:
cd src/Deckster.<GameName>.SampleClient
dotnet run [args]
```

### Web Client
```bash
# Run web client (from root)
./webclient.sh              # Start dev server
./webclient.sh --install    # Install dependencies
./webclient.sh --build      # Build for production
./webclient.sh --preview    # Preview production build

# Or run directly:
cd web-client
npm install
npm run dev                 # Development server at http://localhost:3000
```

### Tests
```bash
# Run all tests
cd src/Deckster.UnitTests
dotnet test

# Run specific test
dotnet test --filter "TestName"
```

### Build
```bash
# Build entire solution
cd src
dotnet build

# Build specific project
cd src/Deckster.<ProjectName>
dotnet build
```

### Code Generation
```bash
# Generate client code (C# and Kotlin) and OpenAPI specs
cd src/Deckster.CodeGenerator
dotnet run

# This generates:
# - C# clients in src/Deckster.Client/Games/
# - Kotlin clients in generated/kotlin/
# - OpenAPI specs in generated/ and decksterapi.yml
```

### Package Publishing
```bash
# Build and copy NuGet packages to ~/nuget
./pack.sh
```

## Architecture

### Communication Model

Deckster uses a dual WebSocket architecture:
1. **Action Socket**: Request/response pattern for player actions
2. **Notification Socket**: Asynchronous server push for game events

Connection lifecycle:
- Join establishes action socket
- Finish join establishes notification socket
- Disconnect can be initiated by client or server (see README.md diagrams)

Important: Close messages must include "Client disconnected" or "Server disconnected" text.

### Project Structure

The solution is organized into folders:
- **10. Server**: `Deckster.Server` - ASP.NET Core WebSocket server
- **20. Libs**: Core libraries
  - `Deckster.Core` - Shared types, protocol, communication primitives
  - `Deckster.Games` - Game logic implementations
  - `Deckster.Client` - C# client SDK (partially generated)
- **15. Sample clients**: Example client implementations for each game
- **30. Code generation**: `Deckster.CodeGenerator` - Generates clients and OpenAPI specs
- **90. Tests**: `Deckster.UnitTests` - NUnit test suite
- **web-client/**: JavaScript web client with Three.js for 3D rendering

### Key Components

**Deckster.Core**
- `Communication/`: WebSocket abstractions (`IClientChannel`, `WebSocketClientChannel`)
- `Games/`: Message types for each game (requests, responses, notifications)
- `Protocol/`: Base message types (`DecksterMessage`, `DecksterRequest`, `DecksterResponse`, `DecksterNotification`)
- `Serialization/`: JSON serialization with polymorphic message support
- `Authentication/`: Login/token models

**Deckster.Games**
- `GameObject`: Base class for all game implementations (stored via Marten)
- Each game folder contains: game logic, state management, player view projections
- Games emit events and respond to player actions asynchronously

**Deckster.Server**
- `Games/`: Game hosting infrastructure (`StandardGameHost`, `GameHostCollection`)
- `Communication/`: WebSocket connection management
- `Controllers/`: REST API for game creation/management
- `Data/`: Marten document database integration
- Uses Swagger/OpenAPI for API documentation

**Deckster.Client**
- `DecksterClient`: Authentication and token management
- `GameApi<TClient>`: Generic API for game operations (create, join, spectate, add bot, start)
- `Games/`: Generated game-specific clients (*.g.cs files)
- `GameClient.cs`: Base class for generated clients

**Code Generation**
- Reads game metadata via reflection from `Deckster.Games` assembly
- Generates type-safe clients with request/notification handling
- Generates OpenAPI schemas from ASP.NET TestHost
- C# clients use `CSharpGameMeta`, Kotlin uses `GameMeta`

**Web Client** (`web-client/`)
- Built with Vite, Three.js, and vanilla JavaScript
- Implements dual WebSocket communication pattern in the browser
- `src/deckster-client.js`: WebSocket connection and game client classes
- `src/three-scene.js`: 3D card rendering with Three.js
- `src/main.js`: Application entry point and UI logic
- Supports all Deckster games with extensible architecture
- ChatRoom game fully implemented as reference

### Important Patterns

1. **Game Implementation**: Inherit from `GameObject`, implement `StartAsync()` and `GetState()`
2. **Messages**: Use `DecksterRequest` for player actions, `DecksterNotification` for server events
3. **Projections**: Games expose player-specific views (e.g., `PlayerViewOfGame`) hiding other players' hands
4. **Code Gen Metadata**: Decorate games with metadata attributes for client generation
5. **Versioning**: Marten handles optimistic concurrency via `Version` property on `GameObject`

### Technology Stack

- .NET 9.0 with nullable reference types enabled
- ASP.NET Core with WebSockets
- Marten for document database (PostgreSQL)
- System.Text.Json for serialization
- NUnit for testing
- Swashbuckle for OpenAPI/Swagger
- Warnings treated as errors

## Development Notes

- All projects use `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`
- The codebase uses implicit usings
- Generated files are marked with `.g.cs` extension
- `decksterapi.yml` in root is the canonical OpenAPI spec (regenerated by CodeGenerator)
- Mobile clients (Android/Kotlin) use gradle build with DTO generation from `decksterapi.yml`
