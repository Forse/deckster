# Deckster Setup Guide for Mac

This guide will help you run Deckster on your Mac using native .NET with PostgreSQL in Docker.

## Quick Start

See [QUICKSTART_NATIVE.md](QUICKSTART_NATIVE.md) for the fastest way to get started!

## Detailed Setup

### Option 1: Native Development (Recommended)

Best for development - fast, debuggable, with persistent database.

### Prerequisites

You currently have .NET SDK 6.0, but need 9.0.

#### Install .NET 9.0 SDK

**Option A: Using Homebrew (Recommended)**
```bash
brew install --cask dotnet-sdk
```

**Option B: Direct Download**
1. Download from: https://dotnet.microsoft.com/download/dotnet/9.0
2. Download "macOS Arm64 Installer" (for M1/M2/M3 Mac) or "macOS x64 Installer" (for Intel Mac)
3. Run the installer

**Verify Installation**
```bash
dotnet --version
# Should show 9.0.x
```

### Setup Steps

1. **Start PostgreSQL**
   ```bash
   ./start-db.sh
   ```

   Wait for: `✅ PostgreSQL is ready!`

2. **Start the Server**
   ```bash
   ./server.sh
   ```

   Wait for: `Now listening on: http://localhost:13992`

3. **Start Web Client** (in a new terminal)
   ```bash
   ./webclient.sh
   ```

   Opens at: http://localhost:3000

### Daily Workflow

```bash
# Terminal 1
./start-db.sh

# Terminal 2
./server.sh

# Terminal 3
./webclient.sh
```

### Database Management

```bash
./start-db.sh --status     # Check status
./start-db.sh --connect    # Connect to database
./start-db.sh --backup     # Backup data
./start-db.sh --logs       # View logs
./start-db.sh --down       # Stop database
./start-db.sh --help       # All commands
```

---

## VS Code Setup (Optional but Recommended)

### Install Extensions

1. **C# Dev Kit** (Microsoft)
   - Provides IntelliSense, debugging, etc.
   - Will also install C# extension

2. **Docker** (Microsoft)
   - Manage containers from VS Code

### Open in VS Code

```bash
# From the deckster directory
code .
```

### Debugging in VS Code

The project should auto-detect as a .NET project. To debug:

1. Open `src/Deckster.Server/Program.cs`
2. Press `F5` or go to `Run → Start Debugging`
3. VS Code will create `.vscode/launch.json` automatically
4. Set breakpoints by clicking left of line numbers

---

## Running the Web Client

Once the server is running, you can start the web client:

```bash
# In a new terminal
./webclient.sh --install    # First time only
./webclient.sh              # Start dev server
```

Open http://localhost:3000 in your browser.

---

## Troubleshooting

### Port 13992 Already in Use

```bash
lsof -i :13992
kill -9 <PID>
```

### PostgreSQL Issues

```bash
# Check status
./start-db.sh --status

# View logs
./start-db.sh --logs

# Restart
./start-db.sh --down
./start-db.sh
```

### .NET Issues

**Wrong .NET version:**
```bash
# Check installed SDKs
dotnet --list-sdks

# If 9.0 not listed, reinstall .NET 9.0 SDK
```

**Build errors:**
```bash
cd src
dotnet clean
dotnet restore
dotnet build
```

### Server Won't Start

```bash
cd src/Deckster.Server
dotnet run --verbosity detailed
```

---

## Quick Start Summary

```bash
# Terminal 1 - Database
./start-db.sh

# Terminal 2 - Server
./server.sh

# Terminal 3 - Web Client
./webclient.sh
```

Open http://localhost:3000 and start playing!

---

## Next Steps

- Check out the [web client README](web-client/README.md)
- Read [CLAUDE.md](CLAUDE.md) for architecture details
- Try different games (ChatRoom is fully functional)
- Explore the API at http://localhost:13992/swagger

## Getting Help

- Check the [main README](README.md)
- Review communication diagrams in `images/`
- Look at sample clients in `src/Deckster.*.SampleClient/`
