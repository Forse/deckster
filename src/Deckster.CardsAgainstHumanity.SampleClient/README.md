# Cards Against Humanity AI Configuration

## Setup Instructions

### 1. Get an OpenAI API Key
1. Go to https://platform.openai.com/
2. Sign up or log in
3. Go to API Keys section
4. Create a new API key
5. Copy the key (starts with `sk-`)

### 2. Set Environment Variable

**On macOS/Linux:**
```bash
export OPENAI_API_KEY="your-api-key-here"
```

**On Windows:**
```cmd
set OPENAI_API_KEY=your-api-key-here
```

**Or permanently in your shell profile:**
Add to `~/.zshrc` or `~/.bashrc`:
```bash
export OPENAI_API_KEY="your-api-key-here"
```

### 3. Alternative AI Services

You can easily swap in other AI services by implementing the `IAiJudgeService` interface:

- **Anthropic Claude**: Use the Anthropic SDK
- **Azure OpenAI**: Use the Azure.AI.OpenAI package
- **Local LLMs**: Use Ollama or similar local inference

### 4. Cost Considerations

- GPT-4o-mini is very cost-effective (~$0.15 per 1M input tokens)
- Each card selection costs roughly $0.001-0.005
- A typical game might cost $0.05-0.25 total
- Set usage limits in your OpenAI account

### 5. Model Options

You can change the model in `OpenAiJudgeService`:
- `gpt-4o-mini` - Fast and cheap, good humor understanding
- `gpt-4o` - More expensive but better at complex humor
- `gpt-3.5-turbo` - Cheaper but less creative

### 6. Customization

Modify the prompts in `OpenAiJudgeService` to:
- Adjust humor style (more/less offensive)
- Focus on specific types of jokes
- Consider player personalities
- Add memory of previous rounds