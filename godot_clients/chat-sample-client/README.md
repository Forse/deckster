# Deckster Chat Room Sample Client (Godot)

A sample Godot 4.5 client demonstrating how to use the auto-generated `ChatRoomClient.gd` to connect to a Deckster chat room server.

## Prerequisites

- Godot 4.5 (located at `C:\godot\godot.exe`)
- Deckster server running on `http://localhost:13992` (or another address)

## Project Structure

```
chat-sample-client/
├── ChatRoomClient.gd    # Auto-generated client from Deckster.CodeGenerator
├── main.tscn            # Main UI scene
├── main.gd              # Main script that uses ChatRoomClient
├── project.godot        # Godot project file
└── README.md            # This file
```

## Running the Server

Before running the client, start the Deckster server:

```bash
# From the deckster repository root
cd src/Deckster.Server
dotnet run
```

The server should start on `http://localhost:13992` (WebSocket at `ws://localhost:13992`).

## Running the Client

### Option 1: Using Godot Editor

1. Open Godot (`C:\godot\godot.exe`)
2. Click "Import"
3. Browse to this directory and select `project.godot`
4. Click "Import & Edit"
5. Press F5 to run the project

### Option 2: Using Command Line

```bash
cd godot_clients/chat-sample-client
C:\godot\godot.exe --path . --debug
```

### Option 3: Running Without Editor

```bash
cd godot_clients/chat-sample-client
C:\godot\godot.exe --headless --path . --main-pack .
```

## Using the Client

1. **Browse and Join Existing Rooms**:
   - Click "Refresh" to see a list of available rooms
   - Each room shows the room name and number of players
   - Click "Join" next to any room to connect directly
   - This joins the existing room without trying to create it

2. **Create or Join Room Manually** (Alternative):
   - The default server URL is `ws://localhost:13992`
   - Change it if your server is running on a different address
   - Enter a room name (default is `godot-room`)
   - If the room doesn't exist, it will be created
   - If it already exists, you'll join it
   - Click "Connect" - this will automatically:
	 - Authenticate you with a random username
	 - Create/join the specified game room
	 - Connect via WebSockets

3. **Send Messages**:
   - Type your message in the input field
   - Press Enter or click "Send"
   - Your messages will appear in the chat log

4. **Receive Messages**:
   - Messages from other players appear in the chat log
   - Your own messages are shown in light blue
   - Other players' messages are shown in white

5. **Disconnect**:
   - Click "Disconnect" to close the connection

## How It Works

### ChatRoomClient.gd

The `ChatRoomClient.gd` file is auto-generated from the Deckster server's API. It provides:

**Signals (Notifications)**:
- `playerSaid(data: Dictionary)` - Emitted when any player sends a message

**Methods (Actions)**:
- `chatAsync(request: Dictionary) -> Dictionary` - Send a message to the chat room
- `poll()` - Process incoming WebSocket messages (must be called regularly)

### Authentication via Headers

The client uses Godot 4's `set_handshake_headers()` method to send the Bearer token during the WebSocket handshake:

```gdscript
var headers = PackedStringArray(["Authorization: Bearer " + auth_token])
action_socket.set_handshake_headers(headers)
action_socket.connect_to_url(server_url + "/chatroom/join/" + game_id)
```

This works with the standard Deckster authentication that expects tokens in the `Authorization` header.

### main.gd

The main script demonstrates:

1. **Authentication**:
   ```gdscript
   # POST to /login to get auth token
   var response = await http.request(server_url + "/login", headers, POST, body)
   auth_token = json["accessToken"]
   ```

2. **Game Creation**:
   ```gdscript
   # POST to /chatroom/create/{roomname} with Bearer token
   var response = await http.request(server_url + "/chatroom/create/godot-room", ...)
   game_id = json["id"]
   ```

3. **WebSocket Handshake**:
   ```gdscript
   # Set Authorization header for WebSocket handshake
   var headers = PackedStringArray(["Authorization: Bearer " + auth_token])
   action_socket.set_handshake_headers(headers)

   # Connect to /chatroom/join/{game_id}
   action_socket.connect_to_url(server_url + "/chatroom/join/" + game_id)

   # Wait for HelloSuccessMessage with connectionId
   var hello = JSON.parse_string(action_socket.get_packet().get_string_from_utf8())
   connection_id = hello["connectionId"]

   # Connect notification socket with same auth header
   notification_socket.set_handshake_headers(headers)
   notification_socket.connect_to_url(server_url + "/chatroom/join/" + connection_id + "/finish")

   # Wait for ConnectSuccessMessage
   # Now ready to use!

   client = ChatRoomClient.new(action_socket, notification_socket)
   ```

4. **Listening for Notifications**:
   ```gdscript
   client.playerSaid.connect(_on_player_said)

   func _on_player_said(data: Dictionary):
	   var sender = data.get("sender", "Unknown")
	   var message = data.get("message", "")
	   add_to_chat("%s: %s" % [sender, message])
   ```

5. **Sending Messages**:
   ```gdscript
   var request = {
	   "message": message
   }
   var response = await client.chatAsync(request)

   if response.get("hasError", false):
	   print("Error: ", response.get("error"))
   ```

6. **Polling for Messages**:
   ```gdscript
   func _process(_delta):
	   if client:
		   client.poll()
   ```

7. **Browsing Available Rooms**:
   ```gdscript
   # Fetch rooms from the server
   http.request(server_url + "/chatroom/games")
   var response = await http.request_completed
   var rooms = JSON.parse_string(response_body.get_string_from_utf8())

   # Display each room with a join button
   for room in rooms:
	   var room_name = room.get("name", "Unknown")
	   var player_count = room["players"].size()
	   add_room_to_list(room_name, player_count)
   ```

8. **Two Connection Flows**:

   **Join Existing Room** (from room list):
   ```gdscript
   func join_existing_room(room_name: String):
	   await login(server_url)  # Authenticate
	   game_id = room_name      # Use room name directly
	   await connect_websockets(server_url)  # Connect (no create)
	   initialize_client()
   ```

   **Create/Join Room** (manual entry):
   ```gdscript
   func connect_to_server():
	   await login(server_url)  # Authenticate
	   await create_game(server_url, room_name)  # Create or join
	   await connect_websockets(server_url)  # Connect
	   initialize_client()
   ```

## Key Features Demonstrated

- ✅ HTTP authentication with bearer tokens
- ✅ RESTful game room creation
- ✅ WebSocket handshake protocol (HelloSuccessMessage, ConnectSuccessMessage)
- ✅ WebSocket connection management (dual sockets)
- ✅ Using auto-generated client class
- ✅ Signal-based event handling
- ✅ Async/await for sending actions
- ✅ Error handling with detailed step feedback
- ✅ Connection state management
- ✅ UI integration with RichTextLabel for chat
- ✅ Room browsing and discovery (fetching active rooms from server)
- ✅ Dynamic UI updates with room lists
- ✅ Two connection flows: join existing vs create/join

## Testing with Multiple Clients

To test the chat functionality:

1. Run the Deckster server
2. Launch this Godot client
3. Run another instance:
   - Open another terminal and run the client again, OR
   - Run a .NET sample client: `cd src/Deckster.ChatRoom.SampleClient && dotnet run`

Messages sent from any client will be broadcast to all connected clients!

## Troubleshooting

**"Authentication failed"**:
- Make sure the Deckster server is running
- Check the server URL is correct (should be `ws://localhost:13992`)
- Verify the server is listening on port 13992

**"Failed to create game"**:
- The server might not have the ChatRoom game registered
- Check server logs for errors

**"Connection Failed"**:
- The server might take a moment to start accepting connections
- Try clicking Connect again after a few seconds

**Messages not appearing**:
- Ensure `client.poll()` is being called in `_process()`
- Check the console for any error messages

## Regenerating ChatRoomClient.gd

If the server API changes, regenerate the client:

```bash
cd src/Deckster.CodeGenerator
dotnet run
```

Then copy the updated file:

```bash
cp generated/godot/chatroom/ChatRoomClient.gd godot_clients/chat-sample-client/
```

## Notes

- Player names are randomly generated on startup
- Connection state is maintained throughout the session
- WebSocket connections are properly cleaned up on exit
- The client uses Godot's built-in `WebSocketPeer` (Godot 4.x)
