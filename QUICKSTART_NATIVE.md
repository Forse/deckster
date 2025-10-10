# Quick Start - Native Development Setup

Run PostgreSQL in Docker, but run the server natively for the best development experience!

## Prerequisites

You need .NET 9.0 SDK installed.

### Install .NET 9.0 SDK

**Option 1: Homebrew (Recommended)**
```bash
brew install --cask dotnet-sdk
```

**Option 2: Direct Download**
1. Go to: https://dotnet.microsoft.com/download/dotnet/9.0
2. Download the installer for your Mac:
   - **Apple Silicon (M1/M2/M3)**: macOS Arm64 Installer
   - **Intel Mac**: macOS x64 Installer
3. Run the installer

**Verify Installation:**
```bash
dotnet --version
# Should show 9.0.x
```

## Setup (First Time Only)

### 1. Install Dependencies

```bash
# Install Node.js packages for web client
cd web-client
npm install
cd ..
```

### 2. Start PostgreSQL

```bash
./start-db.sh
```

Wait for: `✅ PostgreSQL is ready!`

That's it! Database is running and ready.

## Running the Application

You'll need **three terminal windows**:

### Terminal 1: PostgreSQL (if not already running)
```bash
./start-db.sh
# Leave this running
```

### Terminal 2: Server
```bash
./server.sh
```

Wait for: `Now listening on: http://localhost:13992`

### Terminal 3: Web Client
```bash
./webclient.sh
```

Opens at: http://localhost:3000

## Daily Development Workflow

```bash
# Start PostgreSQL (once per session)
./start-db.sh

# In separate terminals:
./server.sh       # Terminal 1
./webclient.sh    # Terminal 2
```

## Database Commands

```bash
./start-db.sh              # Start PostgreSQL
./start-db.sh --down       # Stop PostgreSQL
./start-db.sh --status     # Check status
./start-db.sh --connect    # Connect to database
./start-db.sh --backup     # Backup database
./start-db.sh --logs       # View logs
./start-db.sh --clean      # Delete all data
./start-db.sh --help       # Show all commands
```

## VS Code Integration

### Run from VS Code

1. Open folder in VS Code
2. Press `F5` to start server with debugger
3. Or use Command Palette (`⌘+Shift+P`):
   - "Tasks: Run Task" → "Run Deckster Server"
   - "Tasks: Run Task" → "Run Web Client"

### Set Breakpoints

1. Open any `.cs` file in `src/Deckster.Server/`
2. Click left of line number to set breakpoint
3. Press `F5` to start debugging
4. Breakpoint will hit when code executes

## Configuration

### Use In-Memory Storage (No Database)

Edit `src/Deckster.Server/appsettings.Development.json`:
```json
{
  "Repo": {
    "Type": "InMemory"
  }
}
```

Then restart the server. No database needed!

### Use PostgreSQL (Persistent Storage)

Already configured! Just make sure PostgreSQL is running:
```bash
./start-db.sh --status
```

## Testing

### Run All Tests
```bash
cd src/Deckster.UnitTests
dotnet test
```

### Run Specific Test
```bash
dotnet test --filter "TestName"
```

### Run with Verbose Output
```bash
dotnet test --verbosity detailed
```

## Building

### Build Entire Solution
```bash
cd src
dotnet build
```

### Build Specific Project
```bash
cd src/Deckster.Server
dotnet build
```

### Clean Build
```bash
cd src
dotnet clean
dotnet build
```

## Troubleshooting

### Port 13992 already in use
```bash
lsof -i :13992
kill -9 <PID>
```

### PostgreSQL won't connect
```bash
# Check it's running
./start-db.sh --status

# Check logs
./start-db.sh --logs

# Restart it
./start-db.sh --down
./start-db.sh
```

### Build errors
```bash
cd src
dotnet clean
dotnet restore
dotnet build
```

### "Project file does not exist" error
Make sure you're in the correct directory. All commands assume you're in the repository root.

### Web client won't connect
Make sure the server is running:
```bash
curl http://localhost:13992/chatroom
```

Should return JSON data.

## Advantages of Native Development

✅ **Faster builds** - No Docker image building
✅ **Hot reload** - Code changes reload automatically
✅ **Easy debugging** - Full IDE debugger support
✅ **Faster startup** - Server starts in seconds
✅ **Better logs** - Direct console output
✅ **Persistent database** - PostgreSQL in Docker keeps your data

## Quick Reference

```bash
# Database
./start-db.sh                    # Start PostgreSQL
./start-db.sh --down             # Stop PostgreSQL

# Development
./server.sh                      # Start server
./webclient.sh                   # Start web client

# Server runs at:     http://localhost:13992
# Web client runs at: http://localhost:3000
# Swagger docs at:    http://localhost:13992/swagger

# VS Code
Press F5                         # Debug server
⌘+Shift+P → "Tasks: Run Task"   # Run tasks
```

## Next Steps

Once everything is running:

1. Open http://localhost:3000
2. Login with any username/password (auto-registers)
3. Select "Chat Room"
4. Enter a game name
5. Click "Connect & Join"
6. Start chatting!

Try opening multiple browser tabs to see real-time multiplayer in action.

## More Help

- Full setup guide: [SETUP_MAC.md](SETUP_MAC.md)
- PostgreSQL guide: [POSTGRES_GUIDE.md](POSTGRES_GUIDE.md)
- Web client guide: [web-client/QUICKSTART.md](web-client/QUICKSTART.md)
- Architecture docs: [CLAUDE.md](CLAUDE.md)
