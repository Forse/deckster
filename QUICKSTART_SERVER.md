# Quick Start - Run Deckster Server on Mac

## 🚀 Fastest Way (3 Steps)

### Step 1: Install .NET 9.0 SDK

```bash
brew install --cask dotnet-sdk
```

Verify:
```bash
dotnet --version
# Should show 9.0.x
```

### Step 2: Start PostgreSQL

```bash
./start-db.sh
```

Wait for: `✅ PostgreSQL is ready!`

### Step 3: Start Server

```bash
./server.sh
```

Wait for: `Now listening on: http://localhost:13992`

**Done!** Server is running at http://localhost:13992

---

## 🎮 Run Everything (Server + Web Client)

### Terminal 1: PostgreSQL
```bash
./start-db.sh
```

### Terminal 2: Server
```bash
./server.sh
```

### Terminal 3: Web Client
```bash
./webclient.sh --install    # First time only
./webclient.sh
```

### Open Browser
http://localhost:3000

---

## 💾 Database Commands

```bash
./start-db.sh              # Start PostgreSQL
./start-db.sh --down       # Stop PostgreSQL
./start-db.sh --status     # Check status
./start-db.sh --connect    # Connect to database
./start-db.sh --backup     # Backup database
./start-db.sh --logs       # View logs
./start-db.sh --help       # All commands
```

---

## 📱 In VS Code

Press `F5` to start the server with debugger attached!

Or use **Command Palette** (`⌘+Shift+P`):
- "Tasks: Run Task" → "Run Deckster Server"
- "Tasks: Run Task" → "Run Web Client"

---

## ✅ Test It's Working

### Browser
- Server: http://localhost:13992
- Swagger: http://localhost:13992/swagger
- Web Client: http://localhost:3000

### Command Line
```bash
curl http://localhost:13992/chatroom
```

---

## 🆘 Troubleshooting

### Port 13992 already in use
```bash
lsof -i :13992
kill -9 <PID>
```

### PostgreSQL won't start
```bash
./start-db.sh --status
./start-db.sh --logs
```

### .NET not found
```bash
# Install .NET 9.0
brew install --cask dotnet-sdk

# Verify
dotnet --version
```

### Server won't build
```bash
cd src
dotnet clean
dotnet restore
dotnet build
```

---

## 📚 More Help

- Quick native guide: [QUICKSTART_NATIVE.md](QUICKSTART_NATIVE.md) ⭐
- Full setup guide: [SETUP_MAC.md](SETUP_MAC.md)
- PostgreSQL guide: [POSTGRES_GUIDE.md](POSTGRES_GUIDE.md)
- Web client guide: [web-client/QUICKSTART.md](web-client/QUICKSTART.md)
- Architecture docs: [CLAUDE.md](CLAUDE.md)

---

## ⚡ Helper Commands

```bash
./dev.sh              # Show startup instructions
./dev.sh --status     # Check what's running
./dev.sh --stop       # Stop everything
./dev.sh --help       # Show all options
```
