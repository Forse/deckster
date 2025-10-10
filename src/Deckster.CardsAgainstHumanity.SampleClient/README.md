# Cards Against Humanity AI Configuration

## Setup Instructions

### Option 1: GitHub Copilot (Recommended)

**Step-by-step GitHub Token Generation:**

1. **Go to GitHub Settings**
   - Visit https://github.com/settings/tokens
   - Or: GitHub.com → Click your profile picture → Settings → Developer settings → Personal access tokens → Tokens (classic)

2. **Create New Token**
   - Click "Generate new token" → "Generate new token (classic)"
   - Give it a descriptive name: "Cards Against Humanity AI" or "Deckster Copilot"

3. **Set Expiration**
   - Choose expiration (30 days, 90 days, or custom)
   - For development: 90 days is usually good

4. **Select Required Scopes**
   - ✅ Check `copilot` - Required for Copilot API access
   - ✅ Check `read:user` - Often needed for API authentication
   - ❌ You don't need repo access or other permissions

5. **Generate and Copy Token**
   - Click "Generate token" at the bottom
   - **IMPORTANT**: Copy the token immediately (starts with `ghp_`)
   - You won't be able to see it again after leaving the page

6. **Set Environment Variable**
   ```bash
   export GITHUB_TOKEN="ghp_your_actual_token_here"
   ```

**Prerequisites:**
- You need an active GitHub Copilot subscription
- Individual ($10/month) or Business plan required
- Free tier doesn't include API access

### Option 2: OpenAI API Key
1. Go to https://platform.openai.com/
2. Sign up or log in
3. Go to API Keys section
4. Create a new API key
5. Copy the key (starts with `sk-`)

**Set Environment Variable:**
```bash
export OPENAI_API_KEY="your-api-key-here"
```

### 2. Priority Order

The AI will use services in this order:
1. **GitHub Copilot** (if `GITHUB_TOKEN` is set)
2. **OpenAI** (if `OPENAI_API_KEY` is set)
3. **Random selection** (fallback)

### 3. Alternative AI Services

You can easily swap in other AI services by implementing the `IAiJudgeService` interface:

- **Anthropic Claude**: Use the Anthropic SDK
- **Azure OpenAI**: Use the Azure.AI.OpenAI package
- **Local LLMs**: Use Ollama or similar local inference

### 4. Cost Considerations

**GitHub Copilot:**
- Uses your existing Copilot subscription
- No additional API costs if you have Copilot access
- May have rate limits depending on your plan

**OpenAI:**
- GPT-4o-mini is very cost-effective (~$0.15 per 1M input tokens)
- Each card selection costs roughly $0.001-0.005
- A typical game might cost $0.05-0.25 total
- Set usage limits in your OpenAI account

### 5. Model Options

**For GitHub Copilot** (in `CopilotJudgeService`):
- `gpt-4o` - Best reasoning and humor understanding
- `gpt-4o-mini` - Faster and cheaper
- `gpt-3.5-turbo` - Most economical option

**For OpenAI** (in `OpenAiJudgeService`):
- `gpt-4o-mini` - Fast and cheap, good humor understanding  
- `gpt-4o` - More expensive but better at complex humor
- `gpt-3.5-turbo` - Cheaper but less creative

### 6. Customization

Modify the prompts in `OpenAiJudgeService` to:
- Adjust humor style (more/less offensive)
- Focus on specific types of jokes
- Consider player personalities
- Add memory of previous rounds

### 7. Troubleshooting

**GitHub Token Issues:**
- ❌ "Unauthorized" → Check if `copilot` scope is selected
- ❌ "Forbidden" → Verify you have active Copilot subscription
- ❌ "Token expired" → Generate a new token with longer expiration
- ❌ "Rate limited" → Wait a few minutes, Copilot has usage limits

**Environment Variable Issues:**
```bash
# Check if token is set
echo $GITHUB_TOKEN

# Set token for current session
export GITHUB_TOKEN="ghp_your_token"

# Make permanent (add to ~/.zshrc or ~/.bashrc)
echo 'export GITHUB_TOKEN="ghp_your_token"' >> ~/.zshrc
```

**Testing Your Setup:**
```bash
# Test API access
curl -H "Authorization: Bearer $GITHUB_TOKEN" \
     https://models.inference.ai.azure.com/models
```