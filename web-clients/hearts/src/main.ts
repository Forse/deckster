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

    // Setup connect button
    const connectBtn = document.getElementById('connect-btn');
    if (connectBtn) {
        connectBtn.addEventListener('click', async () => {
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
    }

    console.log('Hearts Web Client ready!');
}

// Wait for DOM to be ready
if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', init);
} else {
    init();
}
