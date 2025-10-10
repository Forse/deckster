# Quick Start: Hybrid AI Poker Bots

## Setup (5 minutes)

### 1. Install Ollama

Download the macOS app: https://ollama.com/download/mac

Or via terminal:
```bash
curl -fsSL https://ollama.com/install.sh | sh
```

### 2. Pull Model

```bash
# Recommended for M1 Pro with 16GB RAM
ollama pull llama3.2:3b
```

### 3. Start Ollama

Launch the Ollama app (you'll see a 🦙 in your menu bar), or:

```bash
ollama serve
```

### 4. Start Deckster

```bash
cd /Users/christianlinchausen/Developer/forse-faghelg-25/deckster
./server.sh --build
```

### 5. Play!

1. Open http://localhost:5000 in your browser
2. Login and create a Texas Hold'em game
3. Click "Add Bot" - you'll get bots with cool personalities!
4. Watch them make strategic decisions powered by AI

## What You Get

### Without Ollama Running
- Bots use **traditional poker AI**
- Fast decisions (<1ms)
- Solid poker strategy
- Different play styles (tight/loose, passive/aggressive)

### With Ollama Running
- Bots use **hybrid LLM + traditional AI**
- LLM adds strategic reasoning and personality
- First decision: 1-2 seconds (then cached)
- More interesting and varied gameplay

## Bot Personalities

You'll see bots like:
- **Kenny 'The Shark' Larsen** - Tight aggressive player
- **Petter 'Chaos' Solberg** - Loose aggressive maniac
- **Kurt 'The Rock' Nilsen** - Only plays premium hands
- **Magnus 'The Professor' Carlsen** - Balanced strategy
- And 8 more!

## Troubleshooting

### "Bot decisions are slow"
Check if Ollama is running: `curl http://localhost:11434/api/tags`

If you want faster bots, the traditional AI still works great without LLM.

### "Can I use a different model?"
Yes! Edit `src/Deckster.Server/AI/HybridPokerAI.cs` line 125:
```csharp
var response = await _ollamaService.GenerateAsync(prompt, "mistral:7b", cancellationToken);
```

### "Server won't build"
Make sure you have .NET 9 SDK installed:
```bash
dotnet --version  # Should show 9.x.x
```

## Next Steps

Read [AI_BOTS.md](AI_BOTS.md) for:
- Detailed architecture explanation
- Performance tuning
- Creating custom personalities
- Advanced configuration

## Quick Test

```bash
# Make sure Ollama is working
ollama run llama3.2:3b "What's a good poker strategy?"

# If that works, start the server
./server.sh --build
```

Enjoy smarter poker bots! 🎮🤖
