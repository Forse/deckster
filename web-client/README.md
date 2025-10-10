# Deckster Web Client

A modern web-based client for the Deckster card game server, built with Three.js for 3D card rendering and vanilla JavaScript for WebSocket communication.

## Features

- **Dual WebSocket Communication**: Implements Deckster's dual-socket architecture (action + notification)
- **3D Card Rendering**: Uses Three.js to render cards in beautiful 3D
- **Multiple Game Support**: Compatible with all Deckster games (ChatRoom, Crazy Eights, UNO, etc.)
- **Responsive UI**: Clean, modern interface that works on different screen sizes
- **Real-time Updates**: Instant game state updates via WebSocket notifications

## Architecture

The web client follows the same communication patterns as the C# client:

### Communication Flow

1. **Authentication**: HTTP POST to `/login` with username/password
2. **Game Join**:
   - Connect action WebSocket to `ws://server/{game}/join/{gameName}`
   - Receive `HelloSuccessMessage` with connection ID
   - Connect notification WebSocket to `ws://server/{game}/join/{connectionId}/finish`
   - Receive `ConnectSuccessMessage`
3. **Gameplay**:
   - Send actions via action socket (request/response)
   - Receive notifications via notification socket (push)
4. **Disconnect**: Close action socket first, then notification socket

### Project Structure

```
web-client/
├── public/
│   └── index.html          # Main HTML with UI panels
├── src/
│   ├── main.js             # Application entry point
│   ├── deckster-client.js  # WebSocket client implementation
│   └── three-scene.js      # Three.js 3D scene management
├── package.json
├── vite.config.js
└── README.md
```

## Getting Started

### Prerequisites

- Node.js 18+ and npm
- Running Deckster server (default: `http://localhost:13992`)

### Installation

```bash
cd web-client
npm install
```

### Development

```bash
npm run dev
```

This starts a development server at `http://localhost:3000` with hot module reloading.

### Build for Production

```bash
npm run build
```

The built files will be in the `dist/` directory.

### Preview Production Build

```bash
npm run preview
```

## Usage

1. Open the web client in your browser (`http://localhost:3000`)
2. Enter server URL (default: `http://localhost:13992`)
3. Enter username and password (will register if new user)
4. Select a game type from the dropdown
5. Enter a game name (or join existing)
6. Click "Connect & Join"

### Chat Room Example

The ChatRoom game is fully implemented as a reference:
- Send and receive chat messages in real-time
- See all connected players
- 3D card visualization in the background

### Other Games

The client provides a foundation for other games:
- Notification handlers for game events
- Request/response methods for player actions
- Extend `GameClient` class for game-specific functionality

## Extending for New Games

To add support for a specific game:

1. **Create a game-specific client class** in `src/deckster-client.js`:

```javascript
export class CrazyEightsClient extends GameClient {
    constructor(actionSocket, notificationSocket, playerData) {
        super(actionSocket, notificationSocket, playerData, 'crazyeights');

        // Setup notification handlers
        this.onNotification = (notification) => {
            switch(notification.type) {
                case 'CrazyEights.ItsYourTurnNotification':
                    // Handle turn notification
                    break;
                // ... more handlers
            }
        };
    }

    async putCard(card) {
        const request = {
            type: 'CrazyEights.PutCardRequest',
            playerId: this.playerData.id,
            card: card
        };
        return await this.sendRequest(request);
    }
}
```

2. **Add to the factory** in `src/deckster-client.js`:

```javascript
export const GameClientFactory = {
    chatroom: (ws1, ws2, pd) => new ChatRoomClient(ws1, ws2, pd),
    crazyeights: (ws1, ws2, pd) => new CrazyEightsClient(ws1, ws2, pd),
    // ...
};
```

3. **Add UI handlers** in `src/main.js`:

```javascript
handleNotification(notification) {
    switch (notification.type) {
        case 'CrazyEights.PlayerPutCardNotification':
            this.scene.animateCardPlay(notification.card);
            break;
        // ... more cases
    }
}
```

## Three.js Scene

The `ThreeScene` class provides:
- **3D Card Rendering**: Creates textured 3D cards with suit/rank
- **Animations**: Card dealing, flying, rotation effects
- **Table Environment**: Realistic poker table with lighting
- **Camera Control**: Perspective camera positioned for optimal viewing

### Adding Cards

```javascript
const card = scene.createCard('Hearts', 'A',
    { x: 0, y: 0, z: 0 },     // position
    { x: 0, y: 0, z: 0 }      // rotation
);

scene.animateCardDeal(card, { x: 5, y: 1, z: 0 }, 1000); // duration in ms
```

## Configuration

Edit `vite.config.js` to change:
- Development server port (default: 3000)
- Proxy settings for API requests
- Build options

## Troubleshooting

### WebSocket Connection Fails

- Ensure Deckster server is running on the specified URL
- Check CORS settings on the server
- Verify the game name exists (or try "Create & Join")

### Cards Not Rendering

- Check browser console for Three.js errors
- Ensure WebGL is supported in your browser
- Try refreshing the page

### Authentication Errors

- Verify server URL is correct
- Check username/password (case-sensitive)
- Look at browser Network tab for response details

## Technologies Used

- **Vite**: Fast build tool and dev server
- **Three.js**: 3D graphics library
- **Native WebSockets**: Browser WebSocket API
- **Vanilla JavaScript**: No framework dependencies

## Future Enhancements

- [ ] Implement full Crazy Eights game UI
- [ ] Add card drag-and-drop interaction
- [ ] Implement spectator mode
- [ ] Add sound effects
- [ ] Mobile touch controls
- [ ] Player avatars
- [ ] Game lobby/browser
- [ ] Replay functionality
