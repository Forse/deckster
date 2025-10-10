# Deckster Copilot Guide

## Architecture Snapshot
- `Deckster.Server` hosts HTTP + WebSocket endpoints; see `Deckster.Server/Controllers/GameController.cs` and `Deckster.Server/Games/GameHostRegistry.cs` for the handshake pipeline.
- `Deckster.Games` contains authoritative game state (`GameObject`) and projections; inspect `Deckster.Games/GameObject.cs` and `Deckster.Server/Games/StandardGameHost.cs` to follow request handling.
- `Deckster.Core` defines cross-cutting primitives: messages in `Deckster.Core/Protocol/DecksterMessage.cs`, JSON helpers in `Deckster.Core/Serialization/DecksterJson.cs`, and player structures under `Deckster.Core/Games/Common`.
- `Deckster.Client` wraps server APIs with generated game clients (`Deckster.Client/Games/*/*Client.g.cs`) and WebSocket plumbing (`Deckster.Client/GameApi.cs`, `Deckster.Client/Games/GameClient.cs`).
- Sample bots and CLIs under `Deckster.*.SampleClient` demonstrate expected flows; they log in, create games, then drive the generated clients.
- Modular loading is starting to land: modules implement `Deckster.Core/Modules/IGameModule.cs`, and `Deckster.Server/Modules/GameModuleLoader.cs` wires assemblies listed in `appsettings.json:GameModules`.
- First examples live in `Deckster.Modules.Uno` and `Deckster.Modules.ChatRoom`, which implement `IGameModule`, register their hosts, and include the corresponding controllers so endpoints light up when the module assemblies are loaded.

## Runtime Flows
- Authentication uses `/login` (`Deckster.Server/Controllers/HomeController.cs`) returning `UserModel` with `AccessToken`; cookie + bearer tokens are both in play.
- Joining games is a two-step WebSocket handshake: `join/{gameName}` starts it, `join/{connectionId}/finish` completes it (`Deckster.Server/Controllers/GameController.cs`).
- `GameHostRegistry` tracks active hosts and coordinates sockets; `StandardGameHost` serialises requests, invokes projections, and persists events via `IRepo`.
- Game logic fires notifications through delegates wired during projection `Create` calls (see `Deckster.Server/Games/Uno/UnoGameHost.cs` and `Deckster.Games/Uno/UnoGame.cs`).
- Persistence defaults to in-memory (`Deckster.Server/Data/InMemoryRepo.cs`) but switches to Marten when `Repo.Type` is set to `Marten` in `Deckster.Server/appsettings.json`.

## Build & Test
- Restore/build everything with `dotnet build Deckster.sln` from `src/`.
- Run the focused test suite via `dotnet test Deckster.UnitTests/Deckster.UnitTests.csproj` (tests use NUnit).
- Launch the ASP.NET Core host locally using `dotnet run --project Deckster.Server/Deckster.Server.csproj` (defaults to the seeded in-memory repo user `Kamuf Larsen`/`hest`).
- Regenerate clients and OpenAPI docs with `dotnet run --project Deckster.CodeGenerator/Deckster.CodeGenerator.csproj`; outputs land under `generated/` at repo root and overwrite `decksterapi.yml`.

## Conventions & Tips
- All JSON goes through `DecksterJson.Options`; add converters there if new message types need special handling.
- New games follow the pattern: define messages under `Deckster.Core/Games/<Game>`, implement `GameObject` + events in `Deckster.Games/<Game>`, add a `GameProjection` + `<Game>GameHost`, then register it in `Deckster.Server/Games/DecksterServiceExtensions.cs`.
- WebSocket channels expect `DecksterRequest` subclasses with meaningful errors; responses commonly use `EmptyResponse` or game-specific DTOs.
- Keep deterministic randomness by driving `GameObject.Seed` and using helpers like `Deckster.Games/Decks.cs` or per-game utilities.
- Use sample clients (e.g. `Deckster.Uno.SampleClient/Program.cs`) to verify flow changes; they reflect the generated client surface area.
- When adding modules, register them via configuration so they are discovered without touching `Startup`; keep `services.AddDeckster()` until all built-in hosts are migrated.
- Keep module assemblies beside the server output (or update `GameModules` with full paths) so `AssemblyLoadContext` can locate them at runtime.

## Data & Persistence
- `IRepo` abstractions (`Deckster.Server/Data/IRepo.cs`) provide both document storage and event streaming; make sure `Events.FlushAsync()` happens when altering end-of-game logic.
- Historic replays pull from Marten streams via `GameController.PreviousGame` endpoints; maintain `GameProjection` `Apply` methods so `HandleAsync` reflection keeps working.
- When adjusting security, update both `UserLoaderMiddleware` and client login helpers (`Deckster.Client/DecksterClient.cs`) to keep cookie + bearer alignment.