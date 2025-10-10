/**
 * Deckster Web Client - Main Application
 */

import { DecksterClient } from './deckster-client.js';
import { ThreeScene } from './three-scene.js';

class DecksterApp {
    constructor() {
        this.client = null;
        this.gameClient = null;
        this.scene = null;
        this.gameType = null;
        this.playerCount = 1;
        this.gameStarted = false;

        this.elements = {
            loginPanel: document.getElementById('login-panel'),
            gamePanel: document.getElementById('game-panel'),
            chatPanel: document.getElementById('chat-panel'),
            loginForm: document.getElementById('login-form'),
            status: document.getElementById('status'),
            playerName: document.getElementById('player-name'),
            currentGame: document.getElementById('current-game'),
            gameStatus: document.getElementById('game-status'),
            playerCount: document.getElementById('player-count'),
            stackSize: document.getElementById('stack-size'),
            potSize: document.getElementById('pot-size'),
            stackInfo: document.getElementById('stack-info'),
            potInfo: document.getElementById('pot-info'),
            chatMessages: document.getElementById('chat-messages'),
            chatInputForm: document.getElementById('chat-input-form'),
            chatInput: document.getElementById('chat-input'),
            disconnectButton: document.getElementById('disconnect-button'),
            addBotButton: document.getElementById('add-bot-button'),
            startGameButton: document.getElementById('start-game-button'),
            pokerActions: document.getElementById('poker-actions'),
            foldButton: document.getElementById('fold-button'),
            checkButton: document.getElementById('check-button'),
            callButton: document.getElementById('call-button'),
            betButton: document.getElementById('bet-button'),
            betAmount: document.getElementById('bet-amount')
        };

        this.init();
    }

    init() {
        // Initialize Three.js scene
        const canvasContainer = document.getElementById('canvas-container');
        this.scene = new ThreeScene(canvasContainer);

        // Setup event listeners
        this.elements.loginForm.addEventListener('submit', (e) => this.handleLogin(e));
        this.elements.chatInputForm.addEventListener('submit', (e) => this.handleChatSubmit(e));
        this.elements.disconnectButton.addEventListener('click', () => this.handleDisconnect());
        this.elements.addBotButton.addEventListener('click', () => this.handleAddBot());
        this.elements.startGameButton.addEventListener('click', () => this.handleStartGame());

        // Poker action listeners
        this.elements.foldButton.addEventListener('click', () => this.handleFold());
        this.elements.checkButton.addEventListener('click', () => this.handleCheck());
        this.elements.callButton.addEventListener('click', () => this.handleCall());
        this.elements.betButton.addEventListener('click', () => this.handleBet());
    }

    showStatus(message, type = 'info') {
        this.elements.status.textContent = message;
        this.elements.status.className = type;
    }

    async handleLogin(event) {
        event.preventDefault();

        const serverUrl = document.getElementById('server-url').value;
        const username = document.getElementById('username').value;
        const password = document.getElementById('password').value;
        const gameType = document.getElementById('game-type').value;
        const gameName = document.getElementById('game-name').value;

        try {
            this.showStatus('Authenticating...', 'info');

            // Login
            this.client = await DecksterClient.loginOrRegister(serverUrl, username, password);
            this.showStatus('Connected! Joining game...', 'success');

            // Join or create game
            try {
                this.gameClient = await this.client.joinGame(gameType, gameName);
            } catch (error) {
                console.log('Game does not exist, creating it...');
                this.showStatus('Creating game...', 'info');
                this.gameClient = await this.client.createAndJoin(gameType, gameName);
            }

            this.showStatus('Successfully connected to game!', 'success');
            this.gameType = gameType;

            // Update UI
            this.elements.playerName.textContent = this.gameClient.playerData.name;
            this.elements.currentGame.textContent = `${gameType} - ${gameName}`;
            this.elements.gameStatus.textContent = 'Waiting for players';

            // Hide login, show game panel
            this.elements.loginPanel.style.display = 'none';
            this.elements.gamePanel.style.display = 'block';

            // Show chat panel for chatroom game
            if (gameType === 'chatroom') {
                this.elements.chatPanel.style.display = 'block';
                this.setupChatRoom();
            }

            // For Texas Hold'em, show poker info and initialize player
            if (gameType === 'texasholdem') {
                this.elements.stackInfo.style.display = 'block';
                this.elements.potInfo.style.display = 'block';

                // Initialize with 1 player (self)
                this.scene.setPlayerCount(1);

                // Fetch initial game state
                this.fetchGameState(gameName);
            }

            // Setup disconnect handler
            this.gameClient.onDisconnected = (reason) => {
                this.handleDisconnected(reason);
            };

            // Setup notification handler
            this.gameClient.onNotification = (notification) => {
                this.handleNotification(notification);
            };

        } catch (error) {
            console.error('Login error:', error);
            this.showStatus(`Error: ${error.message}`, 'error');
        }
    }

    setupChatRoom() {
        if (!this.gameClient || this.gameClient.gameType !== 'chatroom') {
            return;
        }

        // Setup chat-specific event handler
        if (this.gameClient.onPlayerSaid) {
            this.gameClient.onPlayerSaid = (notification) => {
                this.addChatMessage(notification.sender, notification.message);
            };
        }

        // Add system message
        this.addChatMessage('System', `Welcome to the chat room, ${this.gameClient.playerData.name}!`);
    }

    async handleChatSubmit(event) {
        event.preventDefault();

        const message = this.elements.chatInput.value.trim();
        if (!message) {
            return;
        }

        try {
            await this.gameClient.chat(message);
            this.elements.chatInput.value = '';
        } catch (error) {
            console.error('Chat error:', error);
            this.addChatMessage('System', `Error sending message: ${error.message}`);
        }
    }

    addChatMessage(sender, text) {
        const messageDiv = document.createElement('div');
        messageDiv.className = 'chat-message';

        const senderDiv = document.createElement('div');
        senderDiv.className = 'sender';
        senderDiv.textContent = sender;

        const textDiv = document.createElement('div');
        textDiv.className = 'text';
        textDiv.textContent = text;

        messageDiv.appendChild(senderDiv);
        messageDiv.appendChild(textDiv);

        this.elements.chatMessages.appendChild(messageDiv);
        this.elements.chatMessages.scrollTop = this.elements.chatMessages.scrollHeight;
    }

    handleNotification(notification) {
        console.log('Received notification:', notification);

        // Handle different notification types
        switch (notification.type) {
            case 'ChatRoom.ChatNotification':
                this.addChatMessage(notification.sender, notification.message);
                break;

            // Texas Hold'em notifications
            case 'TexasHoldEm.GameStartedNotification':
                this.handleGameStarted(notification);
                break;

            case 'TexasHoldEm.NewRoundStartedNotification':
                this.handleNewRound(notification);
                break;

            case 'TexasHoldEm.ItsYourTurnNotification':
                this.handleYourTurn(notification);
                break;

            case 'TexasHoldEm.NewCardsRevealed':
                this.handleNewCardsRevealed(notification);
                break;

            case 'TexasHoldEm.PlayerBettedNotification':
            case 'TexasHoldEm.PlayerCheckedNotification':
            case 'TexasHoldEm.PlayerCalledNotification':
            case 'TexasHoldEm.PlayerFoldedNotification':
                console.log('Player action:', notification);
                break;

            case 'TexasHoldEm.RoundEndedNotification':
                this.handleRoundEnded(notification);
                break;

            case 'TexasHoldEm.GameEndedNotification':
                this.handleGameEnded(notification);
                break;

            // Other games
            case 'CrazyEights.GameStartedNotification':
                this.elements.gameStatus.textContent = 'Game Started';
                break;

            default:
                console.log('Unhandled notification type:', notification.type);
        }
    }

    // Fetch current game state (for when joining an in-progress game)
    async fetchGameState(gameName) {
        if (!this.client || !this.gameType) return;

        try {
            const response = await fetch(`/api/${this.gameType}/games/${gameName}`, {
                headers: {
                    'Authorization': `Bearer ${this.client.token}`
                }
            });

            if (response.ok) {
                const gameState = await response.json();
                console.log('Game state:', gameState);

                // If game has already started and we have cards, show them
                if (gameState.state && gameState.state !== 'WaitingForPlayers') {
                    // Request current player view
                    // This would need to be implemented based on your API
                }
            }
        } catch (error) {
            console.error('Error fetching game state:', error);
        }
    }

    // Texas Hold'em specific handlers
    handleGameStarted(notification) {
        console.log('Game started!', notification);
        this.gameStarted = true;
        this.elements.gameStatus.textContent = 'Game Started';
        this.elements.startGameButton.style.display = 'none';
        this.elements.addBotButton.style.display = 'none';

        const view = notification.playerViewOfGame;
        this.updateGameView(view);

        // Shuffle animation then deal
        this.scene.shuffleCards();

        // Deal cards after shuffle animation
        if (view && view.cards && view.cards.length > 0) {
            setTimeout(() => {
                this.dealCardsToPlayers(view);
            }, 1000);
        }
    }

    handleNewRound(notification) {
        console.log('New round started!', notification);
        const view = notification.playerViewOfGame;
        this.updateGameView(view);

        // Deal cards animation
        this.dealCardsToPlayers(view);
    }

    handleYourTurn(notification) {
        console.log("It's your turn!", notification);
        this.elements.gameStatus.textContent = 'Your Turn!';
        this.elements.pokerActions.style.display = 'block';

        const view = notification.playerViewOfGame;
        this.updateGameView(view);
    }

    handleNewCardsRevealed(notification) {
        console.log('New cards revealed:', notification);
        // Show community cards on table
        this.scene.revealCommunityCards(notification.cards);
    }

    handleRoundEnded(notification) {
        console.log('Round ended:', notification);
        this.elements.pokerActions.style.display = 'none';
    }

    handleGameEnded(notification) {
        console.log('Game ended:', notification);
        this.gameStarted = false;
        this.elements.gameStatus.textContent = 'Game Ended';
        this.elements.pokerActions.style.display = 'none';
    }

    updateGameView(view) {
        if (!view) return;

        this.elements.stackSize.textContent = view.stackSize || 0;
        this.elements.potSize.textContent = view.potSize || 0;

        // Update player count
        const newPlayerCount = 1 + (view.otherPlayers?.length || 0);
        if (newPlayerCount !== this.playerCount) {
            this.playerCount = newPlayerCount;
            this.elements.playerCount.textContent = this.playerCount;

            // Update dogs in scene
            this.scene.setPlayerCount(this.playerCount);
        }

        // Update start button
        if (!this.gameStarted) {
            if (this.playerCount >= 2) {
                this.elements.startGameButton.disabled = false;
                this.elements.startGameButton.textContent = 'Start Game';
            } else {
                this.elements.startGameButton.disabled = true;
                this.elements.startGameButton.textContent = 'Start Game (need 2+ players)';
            }
        }
    }

    dealCardsToPlayers(view) {
        // Clear existing cards
        this.scene.clearCards();

        // Deal player's cards
        if (view.cards && view.cards.length > 0) {
            view.cards.forEach((card, index) => {
                setTimeout(() => {
                    this.scene.dealCard(card, 'player', index);
                }, index * 200);
            });
        }

        // Show other players have cards (face down)
        if (view.otherPlayers) {
            view.otherPlayers.forEach((player, playerIndex) => {
                // Each player gets 2 cards
                for (let i = 0; i < 2; i++) {
                    setTimeout(() => {
                        this.scene.dealCard(null, `opponent${playerIndex}`, i);
                    }, (view.cards.length + playerIndex * 2 + i) * 200);
                }
            });
        }
    }

    // Action handlers
    async handleAddBot() {
        if (!this.client || this.gameStarted) return;

        try {
            const gameName = document.getElementById('game-name').value;
            const response = await fetch(`/api/${this.gameType}/games/${gameName}/bot`, {
                method: 'POST',
                headers: {
                    'Authorization': `Bearer ${this.client.token}`
                }
            });

            if (response.ok) {
                const oldCount = this.playerCount;
                this.playerCount++;
                this.elements.playerCount.textContent = this.playerCount;
                console.log('Bot added successfully');

                // Update start button
                if (this.playerCount >= 2) {
                    this.elements.startGameButton.disabled = false;
                    this.elements.startGameButton.textContent = 'Start Game';
                }

                // Update scene dogs
                this.scene.setPlayerCount(this.playerCount);
            } else {
                console.error('Failed to add bot');
            }
        } catch (error) {
            console.error('Error adding bot:', error);
        }
    }

    async handleStartGame() {
        if (!this.client || this.gameStarted || this.playerCount < 2) return;

        try {
            const gameName = document.getElementById('game-name').value;
            const response = await fetch(`/api/${this.gameType}/games/${gameName}/start`, {
                method: 'POST',
                headers: {
                    'Authorization': `Bearer ${this.client.token}`
                }
            });

            if (response.ok) {
                console.log('Game started successfully');
                this.elements.gameStatus.textContent = 'Starting game...';
            } else {
                console.error('Failed to start game');
            }
        } catch (error) {
            console.error('Error starting game:', error);
        }
    }

    async handleFold() {
        if (!this.gameClient) return;
        try {
            await this.gameClient.sendRequest({
                type: 'TexasHoldEm.FoldRequest',
                playerId: this.gameClient.playerData.id
            });
            this.elements.pokerActions.style.display = 'none';
        } catch (error) {
            console.error('Fold error:', error);
        }
    }

    async handleCheck() {
        if (!this.gameClient) return;
        try {
            await this.gameClient.sendRequest({
                type: 'TexasHoldEm.CheckRequest',
                playerId: this.gameClient.playerData.id
            });
            this.elements.pokerActions.style.display = 'none';
        } catch (error) {
            console.error('Check error:', error);
        }
    }

    async handleCall() {
        if (!this.gameClient) return;
        try {
            await this.gameClient.sendRequest({
                type: 'TexasHoldEm.CallRequest',
                playerId: this.gameClient.playerData.id
            });
            this.elements.pokerActions.style.display = 'none';
        } catch (error) {
            console.error('Call error:', error);
        }
    }

    async handleBet() {
        if (!this.gameClient) return;
        const amount = parseInt(this.elements.betAmount.value);
        if (isNaN(amount) || amount <= 0) {
            alert('Please enter a valid bet amount');
            return;
        }

        try {
            await this.gameClient.sendRequest({
                type: 'TexasHoldEm.BetRequest',
                playerId: this.gameClient.playerData.id,
                bet: amount
            });
            this.elements.pokerActions.style.display = 'none';
            this.elements.betAmount.value = '';
        } catch (error) {
            console.error('Bet error:', error);
        }
    }

    handleDisconnected(reason) {
        console.log('Disconnected:', reason);
        this.showStatus(`Disconnected: ${reason}`, 'error');
        this.elements.gameStatus.textContent = 'Disconnected';

        // Re-show login panel
        setTimeout(() => {
            this.elements.loginPanel.style.display = 'block';
            this.elements.gamePanel.style.display = 'none';
            this.elements.chatPanel.style.display = 'none';
        }, 2000);
    }

    async handleDisconnect() {
        if (!this.gameClient) {
            return;
        }

        try {
            this.elements.disconnectButton.disabled = true;
            this.elements.gameStatus.textContent = 'Disconnecting...';

            await this.gameClient.disconnect();

            this.elements.loginPanel.style.display = 'block';
            this.elements.gamePanel.style.display = 'none';
            this.elements.chatPanel.style.display = 'none';
            this.elements.chatMessages.innerHTML = '';

            this.gameClient = null;
            this.showStatus('Disconnected successfully', 'success');
        } catch (error) {
            console.error('Disconnect error:', error);
            this.showStatus(`Disconnect error: ${error.message}`, 'error');
        } finally {
            this.elements.disconnectButton.disabled = false;
        }
    }
}

// Initialize app when DOM is ready
if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', () => {
        new DecksterApp();
    });
} else {
    new DecksterApp();
}
