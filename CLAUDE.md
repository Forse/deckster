# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

Deckster is a multiplayer card game server framework with a C#/.NET backend and Kotlin Multiplatform mobile clients. The system enables development of various card games (Uno, Texas Hold'em, Crazy Eights, Yaniv, Gabong, Idiot, Bullshit, Big Two) with real-time communication over WebSockets.

### Communication Architecture

The system uses a dual WebSocket architecture:
- **Action socket**: Request/response pattern for player actions
- **Notification socket**: Asynchronous server push for game events

Connection handshake occurs in two phases:
1. Join (establish action socket)
2. Finish join (establish notification socket)

Disconnect messages must include specific text: "Client disconnected" or "Server disconnected" depending on initiator.

## Build and Run Commands

### Server
```bash
# Run server directly
./server.sh

# Build then run
./server.sh --build

# Clean build then run
./server.sh --clean

# Or navigate to server directory
cd src/Deckster.Server
dotnet run
```

### Testing
```bash
# Run all tests
cd src
dotnet test

# Run specific test
dotnet test --filter "TestName"

# Build solution
dotnet build
```

### Code Generation
The project uses code generation to create client code and OpenAPI specs:
```bash
cd src/Deckster.CodeGenerator
dotnet run
```

This generates:
- C# client code in `src/Deckster.Client/Games/`
- Kotlin client code in `generated/kotlin/`
- OpenAPI specifications in `generated/` and root `decksterapi.yml`

### Sample Clients
Quick-start scripts for running sample game clients:
```bash
./chatroom.sh
./bullshit.sh
./crazyeights.sh
./idiot.sh
```

### NuGet Packages
```bash
# Build and copy packages to local NuGet feed
./pack.sh
```

### Kotlin Multiplatform
```bash
cd kmp
./gradlew build

# Run web app
./gradlew :composeApp:wasmJsBrowserDevelopmentRun
```

## Architecture

### Core Components

**Deckster.Core** (`src/Deckster.Core/`)
- Base protocol definitions (`DecksterRequest`, `DecksterResponse`, `DecksterNotification`, `DecksterMessage`)
- Game-agnostic infrastructure (authentication, communication, serialization)
- Individual game message definitions in `Games/<GameName>/` subdirectories

**Deckster.Games** (`src/Deckster.Games/`)
- Game logic implementations extending `GameObject` base class
- Each game (Uno, Gabong, etc.) in its own subdirectory
- `GameObject` provides: state management, seed-based randomization, async request handling

**Deckster.Server** (`src/Deckster.Server/`)
- ASP.NET Core web server with WebSocket support
- Uses Marten for event sourcing with PostgreSQL or InMemory repo
- Authentication via cookie-based auth
- Controllers in `Controllers/<GameName>/` expose REST endpoints per game
- Game instances managed through `IRepo` abstraction

**Deckster.Client** (`src/Deckster.Client/`)
- Base client library for connecting to games
- Authentication helper: `DecksterClient.LogInOrRegisterAsync(url, username, password)`
- Game-specific clients auto-generated in `Games/<GameName>/` subdirectories

**Deckster.CodeGenerator** (`src/Deckster.CodeGenerator/`)
- Reflection-based code generator
- Discovers `GameObject` subclasses and generates client code
- Creates C# clients (`CsharpClientGenerator`) and Kotlin clients (`KotlinClientGenerator`)
- Generates OpenAPI specs from server endpoints

### Data Flow

1. **Game Creation**: Each game type has a `<GameName>CreatedEvent` that initializes game state
2. **Player Actions**: Players send `DecksterRequest` messages via action socket
3. **Game Updates**: Server processes requests, updates state, sends `DecksterNotification` to players via notification socket
4. **Persistence**: Events stored via Marten (event sourcing), with inline projections for game state

### Key Patterns

**GameObject Implementation**
- Inherit from `GameObject` (in Deckster.Games)
- Implement `StartAsync()` for game initialization
- Use `RespondAsync(playerId, response)` to send responses
- Define request/notification types in Deckster.Core matching namespace

**Adding a New Game**
1. Create game logic class in `src/Deckster.Games/<GameName>/`
2. Define messages in `src/Deckster.Core/Games/<GameName>/`
3. Create controller in `src/Deckster.Server/Controllers/`
4. Run code generator to create client stubs
5. Implement sample client in `src/Deckster.<GameName>.SampleClient/`

**Message Types**
- `DecksterRequest`: Player action requiring response (e.g., `PutCardRequest`)
- `DecksterResponse`: Success/error response to request
- `DecksterNotification`: Broadcast game state update (e.g., `GameStartedNotification`, `ItsYourTurnNotification`)

### Configuration

Server configuration in `src/Deckster.Server/appsettings.json` and `appsettings.local.json`:
- Repository type (InMemory vs Marten/PostgreSQL)
- Database connection strings
- Logging settings

### Technology Stack

- **.NET 9.0**: C# with nullable reference types enabled, warnings treated as errors
- **Marten**: Event sourcing and document database on PostgreSQL
- **ASP.NET Core**: Web framework with WebSocket support
- **Swashbuckle**: OpenAPI/Swagger generation
- **System.Text.Json**: JSON serialization with custom converters
- **Kotlin Multiplatform**: Cross-platform mobile clients (Android/iOS/Web/Desktop)
- **Compose Multiplatform**: UI framework for Kotlin clients

### Solution Structure

The Visual Studio solution (`src/Deckster.sln`) organizes projects into folders:
- `10. Server`: Deckster.Server
- `15. Sample clients`: Example implementations for each game
- `20. Libs`: Deckster.Core, Deckster.Client, Deckster.Games
- `30. Code generation`: Deckster.CodeGenerator, Deckster.Generated.Client
- `90. Tests`: Deckster.UnitTests

### Current Development

The `BigTwo` branch is actively being developed, with recent changes to:
- `src/Deckster.Core/Games/BigTwo/Messages.cs`

The main branch is `main` for pull requests.
