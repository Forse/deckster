import * as THREE from 'three';
import { OrbitControls } from 'three/addons/controls/OrbitControls.js';
import { GabongWebSocketClient } from './gabongClient.js';
import { GabongGameRenderer } from './gameRenderer.js';

class GabongGame {
    constructor() {
        this.serverUrl = sessionStorage.getItem('serverUrl');
        this.accessToken = sessionStorage.getItem('accessToken');
        this.playerName = sessionStorage.getItem('playerName');
        this.gameName = sessionStorage.getItem('gameName');

        if (!this.serverUrl || !this.accessToken || !this.gameName) {
            alert('Missing connection info. Returning to lobby.');
            window.location.href = 'index.html';
            return;
        }

        this.client = null;
        this.renderer = null;
        this.gameState = null;
        this.playerId = null;

        this.initializeUI();
        this.initializeClient();
    }

    initializeUI() {
        document.getElementById('game-name-display').textContent = `Game: ${this.gameName}`;
        document.getElementById('player-name-display').textContent = `Your name: ${this.playerName}`;
        document.getElementById('leave-game-btn').addEventListener('click', () => this.leaveGame());
        document.getElementById('start-game-btn').addEventListener('click', () => this.startGame());
    }

    async startGame() {
        try {
            await this.client.startGame();
            // Hide the button after starting
            document.getElementById('start-game-btn').style.display = 'none';
        } catch (error) {
            console.error('Error starting game:', error);
            this.showError('Failed to start game: ' + error.message);
        }
    }

    addEventLog(message) {
        const eventLog = document.getElementById('event-log-content');
        if (!eventLog) return;

        const timestamp = new Date().toLocaleTimeString();
        const logEntry = document.createElement('div');
        logEntry.textContent = `[${timestamp}] ${message}`;

        eventLog.appendChild(logEntry);

        // Auto-scroll to bottom to show latest events
        eventLog.scrollTop = eventLog.scrollHeight;

        // Keep only last 50 events to avoid memory issues
        while (eventLog.children.length > 50) {
            eventLog.removeChild(eventLog.firstChild);
        }
    }

    async initializeClient() {
        this.client = new GabongWebSocketClient(this.serverUrl, this.gameName, this.accessToken);

        this.client.onConnected = () => this.handleConnected();
        this.client.onGameState = (state) => this.handleGameState(state);
        this.client.onRoundStarted = (notification) => this.handleRoundStarted(notification);
        this.client.onPlayerPutCard = (notification) => this.handlePlayerPutCard(notification);
        this.client.onPlayerDrewCard = (notification) => this.handlePlayerDrewCard(notification);
        this.client.onPlayerDrewPenaltyCard = (notification) => this.handlePlayerDrewPenaltyCard(notification);
        this.client.onPlayerLostTheirTurn = (notification) => this.handlePlayerLostTheirTurn(notification);
        this.client.onRoundEnded = (notification) => this.handleRoundEnded(notification);
        this.client.onGameEnded = (notification) => this.handleGameEnded(notification);
        this.client.onError = (error) => this.showError(error);

        await this.client.connect();
    }

    handleConnected() {
        console.log('Connected to game');
        document.getElementById('loading').style.display = 'none';

        // Initialize 3D renderer
        this.renderer = new GabongGameRenderer(this.client, this.playerName);
        this.renderer.initialize();

        this.addEventLog('Connected to game');

        // Show start button immediately after connecting (default state)
        console.log('Setting initial UI state - showing start button');
        const startButton = document.getElementById('start-game-btn');
        if (startButton) {
            startButton.style.display = 'inline-block';
            console.log('Start button shown on initial connection');
        } else {
            console.error('Start button not found on initial connection!');
        }
        document.getElementById('round-info').textContent = 'Waiting for round to start...';
    }

    handleGameState(state) {
        console.log('=== GAME STATE RECEIVED ===');
        console.log('Full state:', state);
        console.log('Players:', state.players);
        console.log('Cards:', state.cards);
        console.log('Round started:', state.roundStarted);
        console.log('Top of pile:', state.topOfPile);

        if (!state) {
            console.error('State is null or undefined!');
            return;
        }

        this.gameState = state;

        // Find our player ID by matching player name
        if (!this.playerId && state.players && state.players.length > 0) {
            const ourPlayer = state.players.find(p => p.name === this.playerName);
            if (ourPlayer) {
                this.playerId = ourPlayer.id;
                console.log('Found our player ID:', this.playerId, 'for name:', this.playerName);
                // Also set it in the client for sending commands
                this.client.setPlayerId(this.playerId);
            } else {
                console.error('Could not find our player in players list! Name:', this.playerName);
                console.log('Available players:', state.players.map(p => p.name));
            }
        }

        if (this.renderer) {
            console.log('Updating renderer with state');
            this.renderer.updateGameState(state, this.playerId);
        } else {
            console.log('ERROR: Renderer not initialized yet!');
        }

        // Update round info and start button visibility
        const startButton = document.getElementById('start-game-btn');
        console.log('Start button element:', startButton);
        console.log('Round started:', state.roundStarted);

        if (state.roundStarted) {
            console.log('Hiding start button - round is active');
            document.getElementById('round-info').textContent = `Round in progress`;
            if (startButton) startButton.style.display = 'none';
        } else {
            console.log('Showing start button - waiting for round');
            document.getElementById('round-info').textContent = 'Waiting for round to start...';
            if (startButton) {
                startButton.style.display = 'inline-block';
                console.log('Start button display set to:', startButton.style.display);
            } else {
                console.error('Start button element not found!');
            }
        }
    }

    handleRoundStarted(notification) {
        console.log('Round started:', notification);
        this.addEventLog('Round started!');
        if (notification.playerViewOfGame) {
            this.handleGameState(notification.playerViewOfGame);
        }
    }

    handlePlayerPutCard(notification) {
        console.log('Player put card:', notification);

        // Get player name from game state
        const player = this.gameState?.players?.find(p => p.id === notification.playerId);
        const playerName = player?.name || 'Unknown';
        const cardStr = `${notification.card.rank} of ${notification.card.suit}`;

        this.addEventLog(`${playerName} played ${cardStr}`);

        if (this.renderer) {
            this.renderer.animateCardPlayed(notification.playerId, notification.card);
        }
    }

    handlePlayerDrewCard(notification) {
        console.log('Player drew card:', notification);

        const player = this.gameState?.players?.find(p => p.id === notification.playerId);
        const playerName = player?.name || 'Unknown';

        this.addEventLog(`${playerName} drew a card`);

        if (this.renderer) {
            this.renderer.animateCardDrawn(notification.playerId);
        }
    }

    handlePlayerDrewPenaltyCard(notification) {
        console.log('Player drew penalty card:', notification);

        const player = this.gameState?.players?.find(p => p.id === notification.playerId);
        const playerName = player?.name || 'Unknown';

        this.addEventLog(`${playerName} drew a penalty card`);

        if (this.renderer) {
            this.renderer.animateCardDrawn(notification.playerId, true);
        }
    }

    handlePlayerLostTheirTurn(notification) {
        console.log('Player lost their turn:', notification);

        const player = this.gameState?.players?.find(p => p.id === notification.playerId);
        const playerName = player?.name || 'Unknown';

        this.addEventLog(`${playerName} lost their turn: ${notification.lostTurnReason}`);
        this.showError(`Player lost turn: ${notification.lostTurnReason}`, 3000);
    }

    handleRoundEnded(notification) {
        console.log('Round ended:', notification);

        const winner = this.gameState?.players?.find(p => p.id === notification.winnerId);
        const winnerName = winner?.name || 'Unknown';

        this.addEventLog(`Round ended! Winner: ${winnerName}`);
        this.showError('Round ended! Starting new round...', 3000);
    }

    handleGameEnded(notification) {
        console.log('Game ended:', notification);

        this.addEventLog('Game ended!');

        // Show final scores
        const scores = notification.players
            .map(p => `${p.name}: ${p.score}`)
            .join('\n');

        alert(`Game Over!\n\n${scores}`);
    }

    showError(message, duration = 5000) {
        const errorDiv = document.getElementById('error-message');
        errorDiv.textContent = message;
        errorDiv.classList.remove('error-hidden');

        setTimeout(() => {
            errorDiv.classList.add('error-hidden');
        }, duration);
    }

    leaveGame() {
        if (confirm('Are you sure you want to leave the game?')) {
            if (this.client) {
                this.client.disconnect();
            }
            window.location.href = 'index.html';
        }
    }
}

// Start the game when page loads
window.addEventListener('DOMContentLoaded', () => {
    new GabongGame();
});
