# Quick Start Guide

## Step 1: Start the Deckster Server

Open a terminal and run:

```bash
cd src/Deckster.Server
dotnet run
```

Wait for the message:
```
info: Microsoft.Hosting.Lifetime[14]
	  Now listening on: http://localhost:13992
```

Note: The default port is 13992, not 5000!

## Step 2: Run the Godot Client

### Option A: Double-click
- Double-click `run.bat` in this folder

### Option B: Command line
```bash
cd godot_clients/chat-sample-client
C:\godot\godot.exe --path .
```

### Option C: Open in Godot Editor
1. Open `C:\godot\godot.exe`
2. Click "Import"
3. Browse to this folder and select `project.godot`
4. Press F5 to run

## Step 3: Browse Rooms and Connect

1. The client opens with default settings:
   - Server URL: `ws://localhost:13992`
   - Room name: `godot-room`

2. Connect to a room:

   **Option A: Browse and Join Existing Room**
   - Click **Refresh** to see all active rooms
   - Click **Join** next to any room to connect directly
   - This joins the existing room (no creation attempt)

   **Option B: Create or Join Manually**
   - Enter a room name to join/create
   - Click **Connect**
   - Creates the room if it doesn't exist

3. Once connected, the client will:
   - Authenticate with the server
   - Create/join the specified game room
   - Connect via WebSockets

4. You'll see: "Connected! You can now send messages."

5. Type a message and press Enter or click **Send**

## Step 4: Test with Multiple Clients

### Option A: Run another Godot client
- Run `run.bat` again in a new window
- Or run the client again from Godot
- **Important**: Join the same room (use Refresh and Join, or enter the same room name)

### Option B: Run the .NET sample client
```bash
cd src/Deckster.ChatRoom.SampleClient
dotnet run
# When prompted, enter the same room name (e.g., "godot-room")
```

Now send messages from either client - they'll appear in both!

## What You'll See

```
Welcome to Deckster Chat Room!
Your name: Player123
Click 'Connect' to join the chat room
Connecting to ws://localhost:5000...
Connected! You can now send messages.
Player123: Hello from Godot!
Player456: Hello from .NET!
```

## Troubleshooting

**Can't connect?**
- Make sure the server is running (`dotnet run` in `src/Deckster.Server`)
- Check that nothing else is using port 13992
- The client will show which step failed (Authentication, Create Room, or WebSocket connection)

**Godot won't open?**
- Verify Godot is installed at `C:\godot\godot.exe`
- Or edit `run.bat` to point to your Godot installation

**Messages not showing?**
- Check the Godot console (F12) for errors
- Verify you clicked "Connect" first
