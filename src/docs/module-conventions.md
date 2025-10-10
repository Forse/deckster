# Deckster Module Conventions

This repository now treats built-in games as first-class modules. The following conventions keep new modules discoverable and make packaging easy.

## Solution Layout

- Server-facing modules live under `Deckster.Modules.<Game>/`.
- Sample clients keep the existing `Deckster.<Game>.SampleClient/` naming. These can depend on the module project when they need direct access to host helpers.
- Shared abstractions that need to flow between the server and modules belong in `Deckster.Server.Modules/`.

A typical module folder should contain:

```
Deckster.Modules.<Game>/
  Deckster.Modules.<Game>.csproj
  <Game>GameModule.cs
  <Game>GameHost.cs
  <Game>Projection.cs
  Controllers/
  Bots/
  ...
```

Keep runtime-only assets (e.g. embedded resources) inside the module folder. Sample client assets stay in their respective client projects.

## Project References

- `Deckster.Modules.<Game>` projects reference:
  - `Deckster.Core`
  - `Deckster.Games`
  - `Deckster.Server.Modules`
- Modules should no longer reference `Deckster.Server` directly.
- Sample clients continue to reference `Deckster.Client` plus any game-specific projects they require.

## Build & Packaging

- Each module project sets `<IsDecksterModule>true</IsDecksterModule>` so `Directory.Build.targets` copies the compiled `.dll`/`.pdb` into `Deckster.Server/modules/` after a build or publish.
- The copy output can be overridden by setting the `DecksterModuleOutputDir` MSBuild property if a different drop location is needed (for example in CI pipelines).
- When a new module ships independently, publish the module project (or zip the contents of `Deckster.Server/modules/`) alongside any configuration describing how the server should load it.

## Namespacing & Types

- Module namespaces should match the project name (`Deckster.Modules.<Game>`).
- Controllers and game hosts follow `<Game>Controller`, `<Game>GameHost`, and `<Game>Projection` naming to line up with loader expectations.
- Bots or auxiliary types can live under `Deckster.Modules.<Game>.Bots`.

Following these guidelines keeps the module loader happy and avoids circular dependencies between the server and game modules.
