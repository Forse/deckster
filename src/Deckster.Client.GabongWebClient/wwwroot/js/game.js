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
        document.getElementById('leave-game-btn').addEventListener('click', () => this.leaveGame());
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
    }

    handleGameState(state) {
        console.log('Game state:', state);
        this.gameState = state;

        // Find our player ID
        if (!this.playerId && state.players) {
            // The player order matches the websocket connection order
            // We need to identify ourselves - for now use the first player as a guess
            // In a real implementation, the server would tell us our ID
            this.playerId = state.players[0]?.id;
        }

        if (this.renderer) {
            this.renderer.updateGameState(state, this.playerId);
        }

        // Update round info
        if (state.roundStarted) {
            document.getElementById('round-info').textContent = `Round in progress`;
        } else {
            document.getElementById('round-info').textContent = 'Waiting for round to start...';
        }
    }

    handleRoundStarted(notification) {
        console.log('Round started:', notification);
        if (notification.playerViewOfGame) {
            this.handleGameState(notification.playerViewOfGame);
        }
    }

    handlePlayerPutCard(notification) {
        console.log('Player put card:', notification);
        if (this.renderer) {
            this.renderer.animateCardPlayed(notification.playerId, notification.card);
        }
    }

    handlePlayerDrewCard(notification) {
        console.log('Player drew card:', notification);
        if (this.renderer) {
            this.renderer.animateCardDrawn(notification.playerId);
        }
    }

    handlePlayerDrewPenaltyCard(notification) {
        console.log('Player drew penalty card:', notification);
        if (this.renderer) {
            this.renderer.animateCardDrawn(notification.playerId, true);
        }
    }

    handlePlayerLostTheirTurn(notification) {
        console.log('Player lost their turn:', notification);
        this.showError(`Player lost turn: ${notification.lostTurnReason}`, 3000);
    }

    handleRoundEnded(notification) {
        console.log('Round ended:', notification);
        this.showError('Round ended! Starting new round...', 3000);
    }

    handleGameEnded(notification) {
        console.log('Game ended:', notification);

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
