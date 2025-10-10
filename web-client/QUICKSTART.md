# Quick Start Guide

Get the Deckster web client running in 5 minutes!

## Prerequisites

- Node.js 18+ ([download here](https://nodejs.org/))
- Running Deckster server

## Step 1: Start the Deckster Server

In one terminal:

```bash
cd /path/to/deckster
./server.sh
```

The server should start on `http://localhost:13992`

## Step 2: Install Dependencies

In another terminal:

```bash
cd /path/to/deckster/web-client
npm install
```

## Step 3: Start the Web Client

```bash
npm run dev
```

The client will open at `http://localhost:3000`

## Step 4: Connect and Play

1. The login form should be pre-filled with defaults
2. Select "Chat Room" from the game dropdown
3. Enter a game name (e.g., "test-game")
4. Click **Connect & Join**

You're now connected! Try typing a message in the chat.

## Testing with Multiple Players

Open multiple browser tabs/windows to `http://localhost:3000` and login with different usernames. All players will see each other's messages in real-time.

## Trying Other Games

The web client supports all Deckster games. Simply select a different game type from the dropdown:

- **Chat Room** - Fully functional chat (best for testing)
- **Crazy Eights** - Card game (notifications implemented, actions need UI)
- **UNO** - Card game
- **Other games** - Basic connection, extend as needed

## Troubleshooting

**"WebSocket error"**: Make sure the server is running on `http://localhost:13992`

**Blank screen**: Check browser console (F12) for errors

**Authentication failed**: The username will be auto-registered on first use

## Next Steps

- Check out `web-client/README.md` for architecture details
- Explore `src/deckster-client.js` to understand the WebSocket protocol
- Look at `src/three-scene.js` for 3D rendering code
- Extend the client for other game types!
