# Gabong Web Client

A 3D web-based client for playing Gabong card game.

## Features

- 🎮 **3D Graphics** - Built with Three.js for immersive gameplay
- 🃏 **Drag & Drop** - Intuitive card playing with drag and drop
- 👥 **Multiplayer** - Real-time gameplay via WebSocket
- 🎨 **Visual Players** - Each player represented by unique colored shapes
- 🤠 **Gabong Master** - Cowboy hat on the current Gabong master
- 🎯 **Interactive Buttons** - 3D buttons for Gabong, Bonga actions
- ♠️ **Suit Selector** - Visual suit selection when playing 8s

## Running the Client

1. Start the client:
   ```bash
   cd src/Deckster.Client.GabongWebClient
   dotnet run
   ```

2. Open your browser to `https://localhost:5001` (or the port shown in console)

3. Configure the server URL (default: `http://banana.local:13992`)

4. Enter your player name and click "Connect"

5. Create a new game or join an existing one

## Game Controls

### Lobby
- **Connect**: Authenticate with the Deckster server
- **Create Game**: Create a new Gabong game (optional custom name)
- **Refresh**: Update the list of available games
- **Join**: Join an existing game

### In-Game
- **Drag & Drop Cards**: Click and drag your cards to the discard pile to play them
- **Click Stock Pile**: Draw a card from the deck
- **Gabong Button**: Call Gabong when your cards match the top card's value
- **Bonga Button**: Call Bonga for complex combinations
- **Pass**: Available after drawing at least one card

### Playing 8s
When you play an 8, suit selector buttons will appear. Click the desired suit to complete your play.

## Game View

The 3D scene shows:
- **Green Felt Table**: The playing surface
- **Stock Pile** (blue): Draw cards from here
- **Discard Pile** (white): Where played cards go
- **Player Indicators**: Colored geometric shapes representing each player
  - Your cards are displayed in a fan in front of you
  - Other players' cards are shown face-down
- **Cowboy Hat**: Appears on the Gabong master
- **Gabong/Bonga Buttons**: Red and teal 3D buttons on the table

## Camera Controls

- **Left Mouse**: Rotate camera around the table
- **Right Mouse**: Pan the view
- **Mouse Wheel**: Zoom in/out
- **Touch**: Touch and drag to rotate (mobile)

## Configuration

The server URL can be configured in the lobby. Default: `http://banana.local:13992`

Settings are saved to browser localStorage for convenience.

## Technical Details

- **Framework**: ASP.NET Core (serving static files)
- **3D Engine**: Three.js v0.160.0
- **Protocol**: REST API + WebSocket
- **Card Rendering**: Dynamic canvas textures
- **Shadows**: PCF soft shadows for realism

## Troubleshooting

### Can't connect to server
- **Verify the server is running**: Make sure the Deckster server is started
- **Check the server URL**: Must include `http://` or `https://` (default: `http://banana.local:13992`)
- **CORS issue**: The server now has CORS enabled. Make sure you've rebuilt and restarted the server:
  ```bash
  cd src/Deckster.Server
  dotnet build
  dotnet run
  ```
- **Network/Firewall**: Ensure your firewall allows connections to port 13992
- **Check browser console** (F12): Look for detailed error messages

### Cards not appearing
- Wait for the round to start
- Check the browser console for errors
- Refresh the page and rejoin the game

### WebSocket connection fails
- Some networks block WebSocket connections
- Try using a different network
- Check browser console for specific error messages

## Browser Support

Tested on:
- Chrome 90+
- Firefox 88+
- Safari 14+
- Edge 90+

Requires:
- WebGL 2.0 support
- ES6 modules support
- WebSocket support

## Development

### File Structure
```
wwwroot/
  ├── index.html          - Lobby page
  ├── game.html           - Game page
  ├── css/
  │   ├── lobby.css       - Lobby styles
  │   └── game.css        - Game styles
  └── js/
      ├── lobby.js        - Lobby functionality
      ├── game.js         - Game initialization
      ├── gabongClient.js - WebSocket protocol implementation
      ├── cardUtils.js    - Card helper functions
      └── gameRenderer.js - Three.js 3D rendering
```

### Adding Features

To add new features:
1. Update `gameRenderer.js` for visual changes
2. Update `gabongClient.js` for protocol changes
3. Add event handlers in `game.js`
4. Update UI in HTML/CSS files

## License

Part of the Deckster project.
