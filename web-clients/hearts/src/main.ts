import { CardScene } from './graphics/CardScene';
import { GameUI } from './ui/GameUI';
import { HeartsGame } from './game/HeartsGame';

// Generate a GUID (UUID v4)
function generateGuid(): string {
    return 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, (c) => {
        const r = Math.random() * 16 | 0;
        const v = c === 'x' ? r : (r & 0x3 | 0x8);
        return v.toString(16);
    });
}

// Initialize the application
function init() {
    console.log('Initializing Hearts Web Client...');

    // Get canvas container
    const canvasContainer = document.getElementById('canvas-container');
    if (!canvasContainer) {
        console.error('Canvas container not found!');
        return;
    }

    // Initialize graphics scene
    const scene = new CardScene(canvasContainer);
    console.log('3D scene initialized');

    // Initialize UI
    const ui = new GameUI();
    console.log('UI initialized');

    // Initialize game controller
    const game = new HeartsGame(scene, ui);
    console.log('Game controller initialized');

    // UI state management
    const createGameBtn = document.getElementById('create-game-btn');
    const joinGameBtn = document.getElementById('join-game-btn');
    const joinSection = document.getElementById('join-section');
    const createdGameSection = document.getElementById('created-game-section');
    const connectBtn = document.getElementById('connect-btn');
    const createdGameIdInput = document.getElementById('created-game-id') as HTMLInputElement;
    const copyGameIdBtn = document.getElementById('copy-game-id-btn');
    const connectToCreatedBtn = document.getElementById('connect-to-created-btn');

    let currentGameId = '';

    // Show join section
    joinGameBtn?.addEventListener('click', () => {
        if (joinSection) joinSection.style.display = 'block';
        if (createdGameSection) createdGameSection.style.display = 'none';
    });

    // Create game button
    createGameBtn?.addEventListener('click', async () => {
        const playerNameInput = document.getElementById('player-name') as HTMLInputElement;
        const playerName = playerNameInput.value.trim();

        if (!playerName) {
            ui.setConnectionStatus('Please enter your name');
            return;
        }

        try {
            ui.setConnectionStatus('Creating game...');
            if (createGameBtn) (createGameBtn as HTMLButtonElement).disabled = true;

            const serverUrl = 'ws://localhost:13992';
            const gameId = await game.createGame(serverUrl, playerName);

            currentGameId = gameId;
            if (createdGameIdInput) createdGameIdInput.value = gameId;

            if (joinSection) joinSection.style.display = 'none';
            if (createdGameSection) createdGameSection.style.display = 'block';

            ui.setConnectionStatus('Game created successfully!');
            console.log('Game created with ID:', gameId);
        } catch (error) {
            console.error('Failed to create game:', error);
            ui.setConnectionStatus('Failed to create game: ' + (error instanceof Error ? error.message : String(error)));
        } finally {
            if (createGameBtn) (createGameBtn as HTMLButtonElement).disabled = false;
        }
    });

    // Copy game ID button
    copyGameIdBtn?.addEventListener('click', () => {
        if (createdGameIdInput) {
            createdGameIdInput.select();
            navigator.clipboard.writeText(createdGameIdInput.value).then(() => {
                const originalText = copyGameIdBtn.textContent;
                copyGameIdBtn.textContent = 'Copied!';
                setTimeout(() => {
                    copyGameIdBtn.textContent = originalText;
                }, 2000);
            });
        }
    });

    // Connect to created game
    connectToCreatedBtn?.addEventListener('click', async () => {
        const playerNameInput = document.getElementById('player-name') as HTMLInputElement;
        const playerName = playerNameInput.value.trim();

        if (!playerName) {
            ui.setConnectionStatus('Please enter your name');
            return;
        }

        const playerId = generateGuid();
        const serverUrl = 'ws://localhost:13992';

        console.log('Connection details:');
        console.log('- Server URL:', serverUrl);
        console.log('- Player ID:', playerId);
        console.log('- Player Name:', playerName);
        console.log('- Game ID:', currentGameId);

        try {
            await game.connect(serverUrl, playerId, playerName, currentGameId);
        } catch (error) {
            console.error('Failed to connect:', error);
        }
    });

    // Join existing game button
    connectBtn?.addEventListener('click', async () => {
        const inputs = ui.getConnectionInputs();

        // Trim whitespace from inputs
        const playerName = inputs.playerName.trim();
        const gameId = inputs.gameId.trim();

        if (!playerName || !gameId) {
            ui.setConnectionStatus('Please fill in all fields');
            return;
        }

        // Generate player ID and use default server URL
        const playerId = generateGuid();
        const serverUrl = 'ws://localhost:13992';

        console.log('Connection details:');
        console.log('- Server URL:', serverUrl);
        console.log('- Player ID:', playerId);
        console.log('- Player Name:', playerName);
        console.log('- Game ID:', gameId);

        try {
            await game.connect(
                serverUrl,
                playerId,
                playerName,
                gameId
            );
        } catch (error) {
            console.error('Failed to connect:', error);
        }
    });

    console.log('Hearts Web Client ready!');
}

// Wait for DOM to be ready
if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', init);
} else {
    init();
}
