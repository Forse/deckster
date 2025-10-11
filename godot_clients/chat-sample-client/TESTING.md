# Testing Guide

## Recent Fixes Applied

### Issue 1: WebSocket Connection Error
**Problem**: WebSocket connection was failing due to missing authentication.
**Solution**: Used Godot 4's `set_handshake_headers()` method to send the `Authorization: Bearer {token}` header during the WebSocket handshake.

### Issue 2: Room Name Selection
**Problem**: All clients joined the same hardcoded room.
**Solution**: Added a room name input field so users can specify which room to join or create.

## How to Test

### Step 1: Ensure the Deckster Server is Running

Make sure the server is running:

```bash
cd src/Deckster.Server
dotnet run
```

Wait for the server to start and show:
```
info: Microsoft.Hosting.Lifetime[14]
      Now listening on: http://localhost:13992
```

### Step 2: Run the Godot Client

#### Option A: Using the batch file
```bash
cd godot_clients/chat-sample-client
run.bat
```

#### Option B: Using Godot directly
```bash
cd godot_clients/chat-sample-client
C:\godot\godot.exe --path .
```

### Step 3: Test the Connection

1. **Verify Settings**:
   - Server URL: `ws://localhost:13992` (default)
   - Room name: `godot-room` (default, or enter a custom room name)
2. **Click Connect**: Watch the status messages:
   - `Step 1: Authenticating...` - Should succeed
   - `Step 2: Joining room '...'...` - Should succeed
   - `Step 3: Connecting to game...` - Should succeed
3. **Send a Message**: Type a message and press Enter
4. **Verify Receipt**: Your message should appear in the chat log

### Step 4: Test with Multiple Clients

#### Option A: Run another Godot instance
1. Run `run.bat` again in a new terminal window
2. **Important**: Enter the same room name in both clients to chat together
3. Click Connect in the second client

#### Option B: Run the .NET sample client
```bash
cd src/Deckster.ChatRoom.SampleClient
dotnet run
# When prompted, enter the same room name (e.g., "godot-room")
```

Send messages from both clients and verify they appear in both chat windows.

## Expected Behavior

### Successful Connection
```
Your name: GodotPlayer123
Click 'Connect' to join the chat room
Step 1: Authenticating...
Authenticated as GodotPlayer123
Step 2: Joining room 'godot-room'...
Game room created: godot-room
Step 3: Connecting to game...
Action socket connected (ID: xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx)
Notification socket connected
Connected! You can now send messages.
Status: Connected to 'godot-room' as GodotPlayer123
```

### Successful Message Exchange
```
GodotPlayer123: Hello from Godot!
GodotPlayer456: Hello from another client!
```

## Troubleshooting

### Authentication Fails
- Ensure the server is running on port 13992
- Check server logs for errors
- Verify the server has been restarted after the authentication changes

### Connection Timeout
- Check firewall settings
- Ensure no other process is using port 13992
- Try restarting both server and client

### Messages Not Appearing
- Verify `client.poll()` is being called in `_process()`
- Check the Godot console (View → Tool Windows → Output) for errors
- Ensure both sockets connected successfully

## Technical Details

### Authentication Flow
1. **HTTP Login** (`POST /login`)
   - Sends: `{"username": "GodotPlayerXXX", "password": "godot123"}`
   - Receives: `{"accessToken": "..."}`

2. **Game Creation** (`POST /chatroom/create/godot-room`)
   - Header: `Authorization: Bearer {token}`
   - Receives: `{"id": "godot-room"}`

3. **WebSocket Handshake**
   - Set authentication header:
     ```gdscript
     var headers = PackedStringArray(["Authorization: Bearer " + auth_token])
     action_socket.set_handshake_headers(headers)
     ```
   - Action Socket: `ws://localhost:13992/chatroom/join/godot-room`
     - Receives: `HelloSuccessMessage` with `connectionId`
   - Notification Socket: `ws://localhost:13992/chatroom/join/{connectionId}/finish`
     - Receives: `ConnectSuccessMessage`

4. **Ready to Play**
   - Send actions via action socket
   - Receive notifications via notification socket

### Authentication Method
The client uses Godot 4's `set_handshake_headers()` method to send the Bearer token in the `Authorization` header during the WebSocket handshake. This works with the standard Deckster server authentication without any server-side modifications.
