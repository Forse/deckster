# Hybrid AI Poker Bots

Deckster now features advanced poker bots that combine traditional poker AI with local LLM reasoning for more interesting and varied gameplay.

## Architecture

The hybrid AI system uses a two-tier approach:

1. **Traditional Poker AI** - Fast, deterministic poker logic that:
   - Evaluates hand strength (0.0 to 1.0 scale)
   - Calculates pot odds
   - Makes strategic decisions based on play style
   - Determines bet sizing

2. **LLM Layer (Ollama)** - Provides strategic oversight that:
   - Reviews traditional AI decisions
   - Can override decisions based on broader game context
   - Adds personality and unpredictability
   - Cached to minimize latency (60 second cache)

## Bot Personalities

The system includes 12 distinct bot personalities with different play styles:

### Tight Aggressive ("The Sharks")
- **Kenny 'The Shark' Larsen** - Calculated, enters with strong hands, plays aggressively
- **Ola 'Ice Cold' Nordmann** - Patient and disciplined
- **Siv 'The Sniper' Jensen** - Picks spots carefully

### Tight Passive ("The Rocks")
- **Kurt 'The Rock' Nilsen** - Only plays premium hands, rarely bets
- **Kari 'Nana' Traa** - Conservative, waits for the nuts

### Loose Aggressive ("The Maniacs")
- **Petter 'Chaos' Solberg** - Plays almost every hand aggressively
- **Tutta Daskensvans** - Loves action, unpredictable
- **Are 'Mad Dog' N Dal** - Relentless betting and raising

### Loose Passive ("The Fish")
- **Per 'The Tourist' Hansen** - Calls everything, sees every flop
- **Berit 'Bingo' Berg** - Hopes for lucky cards

### Balanced
- **Magnus 'The Professor' Carlsen** - Well-rounded, adapts to situation
- **Marit 'Steady' Bjørgen** - Solid fundamentals

## Setup

### 1. Install Ollama

```bash
# macOS/Linux
curl -fsSL https://ollama.com/install.sh | sh

# Or download from: https://ollama.com
```

### 2. Pull a Small Model

The system is configured to use `llama3.2:1b` (smallest, fastest):

```bash
ollama pull llama3.2:1b
```

Other options:
- `llama3.2:3b` - Better reasoning, slightly slower
- `phi3:mini` - Fast alternative
- `mistral:7b` - Higher quality, much slower

### 3. Start Ollama

```bash
ollama serve
```

This starts Ollama on `http://localhost:11434` (default).

### 4. Configure Deckster

Edit `src/Deckster.Server/appsettings.json`:

```json
{
  "Ollama": {
    "BaseUrl": "http://localhost:11434"
  }
}
```

### 5. Run the Server

```bash
./server.sh --build
```

## How It Works

When a bot needs to make a decision:

1. **Traditional AI evaluates** the situation:
   - Hand strength based on cards
   - Position, pot odds, stack sizes
   - Play style personality (tight/loose, passive/aggressive)
   - Suggests an action (fold/check/call/bet)

2. **LLM is consulted** (if available):
   - Receives game state + traditional AI suggestion
   - Can AGREE (use traditional decision) or override with FOLD/CHECK/CALL/BET
   - Response is cached for 60 seconds to minimize latency

3. **Decision is executed**:
   - If LLM unavailable, falls back to traditional AI
   - If LLM times out, uses traditional AI
   - Bet sizing is always calculated by traditional AI

## Performance

- **Without LLM**: <1ms per decision (pure traditional AI)
- **With LLM (cache hit)**: <1ms
- **With LLM (cache miss)**: 1-5 seconds depending on model
  - `llama3.2:1b`: ~1-2 seconds
  - `llama3.2:3b`: ~2-3 seconds
  - `mistral:7b`: ~5-10 seconds

The hybrid approach ensures gameplay is never blocked - if the LLM is slow or unavailable, the bot falls back to fast traditional AI.

## Disabling LLM

To use only traditional AI (no LLM calls):

1. Don't start Ollama
2. The system will detect it's unavailable and use pure traditional AI

Or modify `TexasHoldEmGameHost.cs`:

```csharp
var hybridAI = new HybridPokerAI(_ollamaService, strategy, _aiLogger, personality.Name, useLLM: false);
```

## Customization

### Add New Personalities

Edit `src/Deckster.Server/AI/BotPersonality.cs`:

```csharp
new("Your Bot Name", PlayStyle.TightAggressive, "Description of play style")
```

### Adjust Play Style Parameters

Edit `src/Deckster.Server/AI/PokerStrategy.cs`:

```csharp
(_tightness, _aggression, _bluffFrequency) = playStyle switch
{
    PlayStyle.TightPassive => (0.8, 0.2, 0.05),  // Adjust these values
    // ...
}
```

- **Tightness** (0.0-1.0): How selective with starting hands
- **Aggression** (0.0-1.0): How often to bet vs check/call
- **Bluff Frequency** (0.0-1.0): How often to bluff

### Change LLM Model

Edit `src/Deckster.Server/AI/HybridPokerAI.cs`:

```csharp
var response = await _ollamaService.GenerateAsync(prompt, "mistral:7b", cancellationToken);
```

## Troubleshooting

### "Ollama unavailable"
- Check Ollama is running: `curl http://localhost:11434/api/tags`
- Verify model is downloaded: `ollama list`

### "LLM too slow"
- Use smaller model: `llama3.2:1b`
- Increase cache duration in `HybridPokerAI.cs`
- Disable LLM entirely

### Bots make weird decisions
- Check logs to see if LLM is overriding traditional AI
- Traditional AI should be solid - LLM adds variance
- Adjust personality parameters if needed

## Architecture Files

- `src/Deckster.Server/AI/IOllamaService.cs` - Ollama interface
- `src/Deckster.Server/AI/OllamaService.cs` - Ollama HTTP client
- `src/Deckster.Server/AI/PokerStrategy.cs` - Traditional poker AI logic
- `src/Deckster.Server/AI/HybridPokerAI.cs` - Combines LLM + traditional AI
- `src/Deckster.Server/AI/BotPersonality.cs` - Bot personality definitions
- `src/Deckster.TexasHoldEm.SampleClient/TexasHoldEmHybridAI.cs` - Bot client
- `src/Deckster.Server/Games/TexasHoldEm/TexasHoldEmGameHost.cs` - Instantiates bots

## Future Enhancements

- [ ] Fine-tune LLM prompts for better strategic decisions
- [ ] Add opponent modeling (track player tendencies)
- [ ] Implement reinforcement learning for adaptive bots
- [ ] Add commentary generation (LLM explains its decisions)
- [ ] Multi-LLM bots (each personality uses different model)
- [ ] Web UI to configure bot personalities
