# Hearts Web Client

A 3D web-based client for the Hearts card game built with TypeScript, three.js, and Vite.

## Features

- 3D card visualization using three.js
- Real-time WebSocket communication with Deckster server
- Interactive card selection and gameplay
- Visual feedback for game events (passing phase, tricks, scoring)
- Responsive UI with game state tracking

## Prerequisites

- Node.js (v18 or higher)
- npm
- Running Deckster Hearts server

## Installation

```bash
npm install
```

## Development

Start the development server:

```bash
npm run dev
```

This will start Vite dev server on http://localhost:3000

## Building for Production

Build the project:

```bash
npm run build
```

Preview the production build:

```bash
npm run preview
```

The build output will be in the `dist/` directory.

## How to Play

1. **Start the Deckster server** (from the root of the Deckster repository):
   ```bash
   cd src/Deckster.Server
   dotnet run
   ```

2. **Open the web client** in your browser (if using dev server, it should open automatically)

3. **Enter connection details**:
   - Player Name: Your display name
   - Game ID: The Hearts game session ID

   Note: The server URL is automatically set to `ws://localhost:13992` and a unique player ID (GUID) is generated automatically.

4. **Click Connect** to join the game

5. **Game Flow**:
   - **Passing Phase**: Select 3 cards by clicking on them, they will be highlighted
   - **Playing Phase**: Click on a card to play it when it's your turn
   - Watch the center area for the current trick
   - Monitor your score in the top-left panel

## Project Structure

```
hearts/
├── src/
│   ├── main.ts              # Application entry point
│   ├── game/
│   │   └── HeartsGame.ts    # Game controller and logic
│   ├── graphics/
│   │   ├── CardScene.ts     # three.js scene management
│   │   └── Card3D.ts        # 3D card rendering
│   └── ui/
│       └── GameUI.ts        # DOM UI management
├── index.html               # HTML template
├── vite.config.ts          # Vite configuration
├── tsconfig.json           # TypeScript configuration
└── package.json            # Dependencies and scripts
```

## Technologies Used

- **TypeScript**: Type-safe development
- **three.js**: 3D graphics rendering
- **Vite**: Fast build tool and dev server
- **WebSocket**: Real-time bidirectional communication
- Generated TypeScript client from Deckster OpenAPI specification

## Controls

- **Mouse hover**: Highlights cards in your hand
- **Click**: Select cards (passing phase) or play cards (your turn)
- **Selected cards**: Elevated and highlighted
- Cards can be deselected by clicking again

## Known Limitations

- Card graphics are simplified (geometric shapes representing suits)
- Player positions are not fully mapped (all opponent cards appear at same positions)
- Production version would benefit from actual card textures/images

## Future Enhancements

- Add card textures with actual rank and suit designs
- Implement proper player position mapping (North, East, South, West)
- Add animation for card dealing and trick collection
- Implement sound effects
- Add chat functionality
- Mobile touch support optimization
- Better error handling and reconnection logic

## Troubleshooting

**Cannot connect to server**:
- Ensure the Deckster server is running on port 13992
- Verify the game ID exists on the server
- Check browser console for connection errors

**Cards not displaying**:
- Check browser console for errors
- Ensure WebGL is supported in your browser

**Build errors**:
- Run `npm install` to ensure all dependencies are installed
- Clear node_modules and reinstall if needed: `rm -rf node_modules && npm install`
