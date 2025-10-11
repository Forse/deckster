extends Control

## WebSocket connections
var action_socket: WebSocketPeer
var notification_socket: WebSocketPeer

## Chat client
var client: ChatRoomClient

## Auth and game info
var auth_token: String = ""
var connection_id: String = ""
var player_id: String = ""
var player_name: String = ""
var game_id: String = ""
var is_connected: bool = false

## UI References
@onready var server_input: LineEdit = $VBoxContainer/ConnectionContainer/ServerInput
@onready var room_input: LineEdit = $VBoxContainer/ConnectionContainer/RoomInput
@onready var connect_button: Button = $VBoxContainer/ConnectionContainer/ConnectButton
@onready var status_label: Label = $VBoxContainer/StatusLabel
@onready var refresh_button: Button = $VBoxContainer/RoomListContainer/RoomListHeader/RefreshButton
@onready var room_list_container: VBoxContainer = $VBoxContainer/RoomListContainer/RoomListScroll/RoomList
@onready var chat_log: RichTextLabel = $VBoxContainer/ChatLog
@onready var message_input: LineEdit = $VBoxContainer/InputContainer/MessageInput
@onready var send_button: Button = $VBoxContainer/InputContainer/SendButton

func _ready():
	# Generate random player name
	player_name = "GodotPlayer" + str(randi() % 1000)

	# Connect UI signals
	connect_button.pressed.connect(_on_connect_button_pressed)
	send_button.pressed.connect(_on_send_button_pressed)
	message_input.text_submitted.connect(_on_message_submitted)
	refresh_button.pressed.connect(_on_refresh_rooms_pressed)

	# Disable send controls initially
	message_input.editable = false
	send_button.disabled = true

	add_to_chat("[color=yellow]Your name: %s[/color]" % player_name)
	add_to_chat("[color=gray]Click 'Connect' to join the chat room[/color]")
	add_to_chat("[color=gray]Click 'Refresh' to see available rooms[/color]")

func _process(_delta):
	# Poll the client every frame to process messages
	if client and is_connected:
		client.poll()

		# Check WebSocket states
		if action_socket:
			action_socket.poll()
			var state = action_socket.get_ready_state()
			if state == WebSocketPeer.STATE_CLOSED:
				_handle_disconnection()

		if notification_socket:
			notification_socket.poll()

func _on_connect_button_pressed():
	if is_connected:
		disconnect_from_server()
	else:
		connect_to_server()

func connect_to_server():
	var server_url = server_input.text
	if server_url.is_empty():
		add_to_chat("[color=red]Error: Please enter a server URL[/color]")
		return

	var room_name = room_input.text.strip_edges()
	if room_name.is_empty():
		add_to_chat("[color=red]Error: Please enter a room name[/color]")
		return

	add_to_chat("[color=cyan]Step 1: Authenticating...[/color]")
	status_label.text = "Status: Authenticating..."
	connect_button.disabled = true

	# Step 1: Login to get auth token
	if not await login(server_url):
		connect_button.disabled = false
		return

	add_to_chat("[color=cyan]Step 2: Creating/Joining room '%s'...[/color]" % room_name)
	status_label.text = "Status: Creating/Joining room..."

	# Step 2: Create a game room (or join if it exists)
	if not await create_game(server_url, room_name):
		connect_button.disabled = false
		return

	add_to_chat("[color=cyan]Step 3: Connecting to game...[/color]")
	status_label.text = "Status: Connecting..."

	# Step 3: Connect to the game via WebSocket
	if not await connect_websockets(server_url):
		connect_button.disabled = false
		return

	# Success!
	initialize_client()

func login(server_url: String) -> bool:
	# Convert ws:// to http://
	var http_url = server_url.replace("ws://", "http://").replace("wss://", "https://")

	var http = HTTPRequest.new()
	add_child(http)

	var body = JSON.stringify({
		"username": player_name,
		"password": "godot123"
	})

	var headers = ["Content-Type: application/json"]
	http.request(http_url + "/login", headers, HTTPClient.METHOD_POST, body)

	var response = await http.request_completed
	http.queue_free()

	var result = response[0]
	var response_code = response[1]
	var response_body = response[3]

	if result != HTTPRequest.RESULT_SUCCESS or response_code != 200:
		add_to_chat("[color=red]Authentication failed: %d[/color]" % response_code)
		status_label.text = "Status: Auth Failed"
		return false

	var json = JSON.parse_string(response_body.get_string_from_utf8())
	if json == null or not json.has("accessToken"):
		add_to_chat("[color=red]Invalid auth response[/color]")
		status_label.text = "Status: Auth Failed"
		return false

	auth_token = json["accessToken"]
	add_to_chat("[color=green]Authenticated as %s[/color]" % player_name)
	return true

func create_game(server_url: String, room_name: String) -> bool:
	var http_url = server_url.replace("ws://", "http://").replace("wss://", "https://")

	var http = HTTPRequest.new()
	add_child(http)

	var headers = [
		"Content-Type: application/json",
		"Authorization: Bearer " + auth_token
	]

	http.request(http_url + "/chatroom/create/" + room_name, headers, HTTPClient.METHOD_POST, "")

	var response = await http.request_completed
	http.queue_free()

	var result = response[0]
	var response_code = response[1]
	var response_body = response[3]

	if result != HTTPRequest.RESULT_SUCCESS or response_code != 200:
		add_to_chat("[color=red]Failed to create game: %d[/color]" % response_code)
		add_to_chat("[color=gray]%s[/color]" % response_body.get_string_from_utf8())
		status_label.text = "Status: Create Failed"
		return false

	var json = JSON.parse_string(response_body.get_string_from_utf8())
	if json == null or not json.has("id"):
		add_to_chat("[color=red]Invalid create game response[/color]")
		status_label.text = "Status: Create Failed"
		return false

	game_id = json["id"]
	add_to_chat("[color=green]Game room created: %s[/color]" % game_id)
	return true

func connect_websockets(server_url: String) -> bool:
	# Step 3a: Connect action socket
	action_socket = WebSocketPeer.new()

	# Set the Authorization header for the WebSocket handshake
	var headers = PackedStringArray(["Authorization: Bearer " + auth_token])
	action_socket.set_handshake_headers(headers)

	var action_url = server_url + "/chatroom/join/" + game_id
	print("DEBUG: Connecting to WebSocket URL: ", action_url)
	print("DEBUG: Using game_id: ", game_id)
	var err = action_socket.connect_to_url(action_url)

	if err != OK:
		add_to_chat("[color=red]Failed to connect action socket: %d[/color]" % err)
		status_label.text = "Status: Connection Failed"
		return false

	# Wait for connection
	for i in range(50):  # 5 second timeout
		action_socket.poll()
		if action_socket.get_ready_state() == WebSocketPeer.STATE_OPEN:
			break
		await get_tree().create_timer(0.1).timeout

	if action_socket.get_ready_state() != WebSocketPeer.STATE_OPEN:
		add_to_chat("[color=red]Action socket failed to connect[/color]")
		status_label.text = "Status: Connection Failed"
		return false

	# Wait for HelloSuccessMessage
	for i in range(50):
		action_socket.poll()
		if action_socket.get_available_packet_count() > 0:
			break
		await get_tree().create_timer(0.1).timeout

	if action_socket.get_available_packet_count() == 0:
		add_to_chat("[color=red]No hello message received[/color]")
		status_label.text = "Status: Handshake Failed"
		return false

	var packet = action_socket.get_packet()
	var hello_json = JSON.parse_string(packet.get_string_from_utf8())

	if hello_json == null or not hello_json.has("connectionId"):
		add_to_chat("[color=red]Invalid hello message[/color]")
		status_label.text = "Status: Handshake Failed"
		return false

	connection_id = hello_json["connectionId"]
	if hello_json.has("player"):
		player_id = hello_json["player"].get("id", "")

	add_to_chat("[color=green]Action socket connected (ID: %s)[/color]" % connection_id)

	# Step 3b: Connect notification socket
	notification_socket = WebSocketPeer.new()

	# Set the Authorization header for the notification socket as well
	notification_socket.set_handshake_headers(headers)

	var notification_url = server_url + "/chatroom/join/" + connection_id + "/finish"
	err = notification_socket.connect_to_url(notification_url)

	if err != OK:
		add_to_chat("[color=red]Failed to connect notification socket: %d[/color]" % err)
		status_label.text = "Status: Connection Failed"
		return false

	# Wait for connection
	for i in range(50):
		notification_socket.poll()
		if notification_socket.get_ready_state() == WebSocketPeer.STATE_OPEN:
			break
		await get_tree().create_timer(0.1).timeout

	if notification_socket.get_ready_state() != WebSocketPeer.STATE_OPEN:
		add_to_chat("[color=red]Notification socket failed to connect[/color]")
		status_label.text = "Status: Connection Failed"
		return false

	# Wait for ConnectSuccessMessage
	for i in range(50):
		notification_socket.poll()
		if notification_socket.get_available_packet_count() > 0:
			break
		await get_tree().create_timer(0.1).timeout

	if notification_socket.get_available_packet_count() > 0:
		var _finish_packet = notification_socket.get_packet()
		# Just consume the finish message

	add_to_chat("[color=green]Notification socket connected[/color]")
	return true

func initialize_client():
	# Create the chat client
	client = ChatRoomClient.new(action_socket, notification_socket)

	# Connect to game notification signals
	client.playerSaid.connect(_on_player_said)

	is_connected = true
	status_label.text = "Status: Connected to '%s' as %s" % [game_id, player_name]
	connect_button.text = "Disconnect"
	connect_button.disabled = false
	server_input.editable = false
	room_input.editable = false

	# Enable send controls
	message_input.editable = true
	send_button.disabled = false
	message_input.grab_focus()

	add_to_chat("[color=green]Connected! You can now send messages.[/color]")

func disconnect_from_server():
	if action_socket:
		action_socket.close()
	if notification_socket:
		notification_socket.close()

	_handle_disconnection()

func _handle_disconnection():
	is_connected = false
	status_label.text = "Status: Disconnected"
	connect_button.text = "Connect"
	connect_button.disabled = false
	server_input.editable = true
	room_input.editable = true

	# Disable send controls
	message_input.editable = false
	send_button.disabled = true

	add_to_chat("[color=yellow]Disconnected from server[/color]")

## ====================================================
## Signal Handlers (Game Notifications)
## ====================================================

func _on_player_said(data: Dictionary):
	var sender = data.get("sender", "Unknown")
	var message = data.get("message", "")

	# Color our own messages differently
	if sender == player_name:
		add_to_chat("[color=lightblue][b]%s:[/b] %s[/color]" % [sender, message])
	else:
		add_to_chat("[b]%s:[/b] %s" % [sender, message])

## ====================================================
## Game Action Methods
## ====================================================

func send_message(message: String):
	if not is_connected or not client:
		add_to_chat("[color=red]Error: Not connected to server[/color]")
		return

	if message.is_empty():
		return

	var request = {
		"message": message
	}

	# All action methods are async and return a response
	var response = await client.chatAsync(request)

	# Check for errors
	if response.get("hasError", false):
		var error = response.get("error", "Unknown error")
		add_to_chat("[color=red]Failed to send message: %s[/color]" % error)
	# Note: We don't need to add our message to chat here because
	# the server will broadcast it back to us via the playerSaid notification

## ====================================================
## UI Event Handlers
## ====================================================

func _on_send_button_pressed():
	var message = message_input.text.strip_edges()
	if message.is_empty():
		return

	send_message(message)
	message_input.clear()

func _on_message_submitted(text: String):
	_on_send_button_pressed()

## ====================================================
## Helper Methods
## ====================================================

func add_to_chat(text: String):
	chat_log.append_text(text + "\n")
	# Auto-scroll is enabled in the scene

## ====================================================
## Room List Methods
## ====================================================

func _on_refresh_rooms_pressed():
	refresh_rooms()

func refresh_rooms():
	var server_url = server_input.text
	if server_url.is_empty():
		add_to_chat("[color=red]Error: Please enter a server URL first[/color]")
		return

	var http_url = server_url.replace("ws://", "http://").replace("wss://", "https://")

	var http = HTTPRequest.new()
	add_child(http)

	# Fetch the list of chat rooms
	http.request(http_url + "/chatroom/games")

	var response = await http.request_completed
	http.queue_free()

	var result = response[0]
	var response_code = response[1]
	var response_body = response[3]

	if result != HTTPRequest.RESULT_SUCCESS or response_code != 200:
		add_to_chat("[color=red]Failed to fetch rooms: %d[/color]" % response_code)
		return

	var json = JSON.parse_string(response_body.get_string_from_utf8())
	if json == null:
		add_to_chat("[color=red]Invalid response from server[/color]")
		return

	# Clear existing room list
	for child in room_list_container.get_children():
		child.queue_free()

	# Add rooms to the list
	if json is Array and json.size() > 0:
		for room in json:
			print("DEBUG: Room data: ", JSON.stringify(room))
			# Try both camelCase and PascalCase
			var room_name = room.get("name", room.get("Name", "Unknown"))
			var player_count = 0
			var players = room.get("players", room.get("Players", []))
			if players is Array:
				player_count = players.size()

			print("DEBUG: Extracted room_name: ", room_name, ", player_count: ", player_count)
			add_room_to_list(room_name, player_count)

		add_to_chat("[color=cyan]Found %d room(s)[/color]" % json.size())
	else:
		var no_rooms_label = Label.new()
		no_rooms_label.text = "No rooms available"
		no_rooms_label.add_theme_color_override("font_color", Color(0.6, 0.6, 0.6))
		room_list_container.add_child(no_rooms_label)
		add_to_chat("[color=gray]No rooms found[/color]")

func add_room_to_list(room_name: String, player_count: int):
	var room_item = HBoxContainer.new()

	var room_label = Label.new()
	room_label.text = "%s (%d player%s)" % [room_name, player_count, "s" if player_count != 1 else ""]
	room_label.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	room_item.add_child(room_label)

	var join_button = Button.new()
	join_button.text = "Join"
	join_button.pressed.connect(_on_join_room_pressed.bind(room_name))
	room_item.add_child(join_button)

	room_list_container.add_child(room_item)

func _on_join_room_pressed(room_name: String):
	if is_connected:
		add_to_chat("[color=yellow]Already connected. Disconnect first to join another room.[/color]")
		return

	# Fill the room name and use the normal connect flow
	# This will attempt to create/join the room
	room_input.text = room_name
	add_to_chat("[color=cyan]Joining room: %s[/color]" % room_name)
	connect_to_server()

## ====================================================
## Cleanup
## ====================================================

func _exit_tree():
	disconnect_from_server()
