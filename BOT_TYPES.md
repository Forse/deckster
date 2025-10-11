# Texas Hold'em Bot Types

Your Deckster poker game now supports **two different types of AI bots** that you can play against!

## 🤖 Bot Types

### 1. Hybrid Bots (Traditional AI + LLM)

**How they work:**
- Use traditional poker AI to calculate hand strength, pot odds, and make baseline decisions
- Consult LLM (Ollama) for strategic oversight and personality
- LLM can override traditional AI decisions based on broader strategy
- **Fast and reliable** with interesting personality touches

**Personalities:**
- Kenny 'The Shark' Larsen (Tight Aggressive)
- Ola 'Ice Cold' Nordmann (Tight Aggressive)
- Siv 'The Sniper' Jensen (Tight Aggressive)
- Kurt 'The Rock' Nilsen (Tight Passive)
- Kari 'Nana' Traa (Tight Passive)
- Petter 'Chaos' Solberg (Loose Aggressive)
- Tutta Daskensvans (Loose Aggressive)
- Are 'Mad Dog' N Dal (Loose Aggressive)
- Per 'The Tourist' Hansen (Loose Passive)
- Berit 'Bingo' Berg (Loose Passive)
- Magnus 'The Professor' Carlsen (Balanced)
- Marit 'Steady' Bjørgen (Balanced)

**Performance:**
- First decision: 1-2 seconds (cached for 60 seconds)
- Subsequent similar situations: < 1ms (from cache)
- Falls back to traditional AI if LLM is unavailable

### 2. Pure LLM Bots (LLM Only)

**How they work:**
- **100% decision making by LLM** (no traditional poker AI)
- LLM gets full game context and makes all choices
- More creative, unpredictable, and human-like
- Can make unconventional plays that surprise you

**Personalities:**
- Thor 'The Viking' Heyerdahl (Adventurous risk-taker)
- Edvard 'The Artist' Munch (Emotional and intuitive)
- Roald 'The Explorer' Amundsen (Methodical and patient)
- Sonja 'The Queen' Henie (Elegant and graceful)
- Henrik 'The Playwright' Ibsen (Dramatic and psychological)
- Liv 'The Gambler' Ullmann (Passionate and unconventional)

**Performance:**
- First decision: 2-4 seconds (cached for 30 seconds)
- Subsequent similar situations: < 1ms (from cache)
- Falls back to safe play (CHECK/FOLD) if LLM is unavailable

## 🎮 How to Use

### Adding Bots to Your Game

When you click **"Add Bot"** in the UI, the system automatically **alternates** between bot types:
- 1st bot: Hybrid
- 2nd bot: Pure LLM
- 3rd bot: Hybrid
- 4th bot: Pure LLM
- And so on...

This gives you a **mix of both bot types** for interesting gameplay!

### Bot Selection in Logs

You'll see log messages like:
```
Adding HYBRID bot: Kenny 'The Shark' Larsen (TightAggressive - A calculated player...)
Adding PURE LLM bot: Thor 'The Viking' Heyerdahl - You're an adventurous risk-taker...
```

## 🧪 Which Type is Better?

### Hybrid Bots Are Better If:
- ✅ You want consistent, solid poker strategy
- ✅ You want faster decisions
- ✅ You want bots with defined play styles (tight/loose, aggressive/passive)
- ✅ You're testing the game and need reliability

### Pure LLM Bots Are Better If:
- ✅ You want more human-like, creative gameplay
- ✅ You want to see what an LLM does with "zero poker knowledge"
- ✅ You enjoy unpredictable opponents
- ✅ You're experimenting with AI poker strategies
- ✅ You want the "novelty factor" of pure AI decisions

## 🔧 Technical Details

### Files Created

**Pure LLM Bot:**
- `src/Deckster.Server/AI/PureLLMPokerAI.cs` - Pure LLM decision engine
- `src/Deckster.Server/AI/LLMBotPersonality.cs` - Pure LLM bot personalities
- `src/Deckster.Server/Games/TexasHoldEm/TexasHoldEmPureLLMBot.cs` - Bot implementation

**Game Host:**
- `src/Deckster.Server/Games/TexasHoldEm/TexasHoldEmGameHost.cs` - Updated to support both bot types

### Configuration

Both bot types use:
- **Model**: llama3.2:3b (configurable in each AI class)
- **Ollama URL**: http://localhost:11434 (from appsettings.json)
- **Caching**: Enabled to reduce LLM calls for similar situations

### Decision Caching

Both bot types cache decisions to improve performance:
- **Hybrid**: 60-second cache
- **Pure LLM**: 30-second cache
- Cache key based on: hole cards, community cards, current bet, pot size

## 🎯 Summary

You now have **the best of both worlds**:

1. **Hybrid Bots**: Solid poker fundamentals + LLM personality
2. **Pure LLM Bots**: 100% AI-driven decisions for maximum creativity

The game automatically alternates between them, giving you a diverse and interesting poker experience!

Enjoy! 🎰🤖
