# Modular Deckster Roadmap

## 0. Status Check (Done)
- Added shared module interface `Deckster.Core/Modules/IGameModule.cs` and server loader.
- Created `Deckster.Modules.Uno` with `UnoGameHost`, `UnoProjection`, controller, and bot; wired it via configuration.

## 1. Stabilise Module Infrastructure (In Progress)
- [x] Finalise module discovery paths (dev vs prod) and copy/install story.
- [x] Extract common server plumbing (`StandardGameHost`, projections, in-memory bots) into a lightweight shared package to remove direct `Deckster.Server` dependency from modules.
- [x] Decide project naming/layout convention (e.g. `Deckster.Modules.<Game>.Server`, `.Shared`, `.Client`, `.Sample`).
- Guidance captured in `docs/module-conventions.md`.

## 2. Port Remaining Built-In Games (Repeatable Pattern)
For each game (Bullshit, ChatRoom, CrazyEights, Gabong, Idiot, TexasHoldEm, Yaniv):
- [x] Bullshit migrated to module project with module-hosted bot and configuration updates.
- [x] ChatRoom migrated to module project, server wiring removed, sample trimmed.
- [x] CrazyEights migrated to module project with module-hosted bot and configuration updates.
- [x] Gabong migrated to module project with bot relocation and configuration updates.
- [x] Idiot migrated to module project with bot/state relocation and configuration updates.
- [x] TexasHoldEm migrated to module project with bot relocation and configuration updates.
- [x] Yaniv migrated to module project with bot/helper relocation and configuration updates.

## 3. Client & Shared Surface Area
- [x] Split generated client code per game into module-friendly locations (adjust `Deckster.CodeGenerator`).
- [x] Provide package/assembly entry points so the main client can discover game-specific helpers dynamically.

## 4. Tooling & Build Pipeline
- [ ] Update solution structure and CI scripts to build/publish modules independently.
- [ ] Add post-build copy or NuGet packaging for modules to simplify deployment.

## 5. Documentation & Cleanup
- [ ] Document module authoring guidelines in `.github/copilot-instructions.md`/README.
- [ ] Remove dead code and ensure tests cover modular loading paths.
