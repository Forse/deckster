// WebSocket client for Gabong protocol

export class GabongWebSocketClient {
    constructor(serverUrl, gameName, accessToken) {
        this.serverUrl = serverUrl;
        this.gameName = gameName;
        this.accessToken = accessToken;
        this.playerId = null;

        this.actionSocket = null;
        this.eventSocket = null;
        this.connectionId = null;
        this.connected = false;

        // Event handlers
        this.onGameState = null;
        this.onRoundStarted = null;
        this.onPlayerPutCard = null;
        this.onPlayerDrewCard = null;
        this.onPlayerDrewPenaltyCard = null;
        this.onPlayerLostTheirTurn = null;
        this.onRoundEnded = null;
        this.onGameEnded = null;
        this.onError = null;
        this.onConnected = null;
    }

    async connect() {
        try {
            console.log('Connecting to server:', this.serverUrl);
            console.log('Game name:', this.gameName);

            // Create HTTP URL for initial join
            const wsUrl = this.serverUrl.replace('http://', 'ws://').replace('https://', 'wss://');
            console.log('WebSocket base URL:', wsUrl);

            // Connect action socket (player -> server)
            const actionUrl = `${wsUrl}/gabong/join/${encodeURIComponent(this.gameName)}?access_token=${encodeURIComponent(this.accessToken)}`;
            console.log('Connecting to WebSocket:', actionUrl);

            this.actionSocket = new WebSocket(actionUrl);

            this.actionSocket.onopen = () => this.handleActionSocketOpen();
            this.actionSocket.onmessage = (event) => this.handleActionMessage(event);
            this.actionSocket.onerror = (error) => {
                console.error('WebSocket error:', error);
                this.handleError(error);
            };
            this.actionSocket.onclose = (event) => {
                console.log('WebSocket closed:', event.code, event.reason);
                this.handleDisconnect();
            };

        } catch (error) {
            console.error('Connection error:', error);
            this.onError?.(error.message);
        }
    }

    async handleActionSocketOpen() {
        console.log('Action socket connected');
    }

    async handleActionMessage(event) {
        const message = JSON.parse(event.data);
        console.log('Action message:', message);

        // First message should contain connection ID
        if (message.connectionId) {
            this.connectionId = message.connectionId;
            await this.connectEventSocket();
            return;
        }

        // Handle PlayerViewOfGame responses (use 'type' field)
        if (message.type === 'Gabong.PlayerViewOfGame') {
            console.log('Received PlayerViewOfGame response on action socket');
            this.onGameState?.(message);
            return;
        }

        // Handle responses with $type
        if (message.$type) {
            this.handleResponse(message);
        }
    }

    async connectEventSocket() {
        const wsUrl = this.serverUrl.replace('http://', 'ws://').replace('https://', 'wss://');
        const eventUrl = `${wsUrl}/gabong/join/${this.connectionId}/finish?access_token=${encodeURIComponent(this.accessToken)}`;

        this.eventSocket = new WebSocket(eventUrl);
        this.eventSocket.onopen = () => this.handleEventSocketOpen();
        this.eventSocket.onmessage = (event) => this.handleEventMessage(event);
        this.eventSocket.onerror = (error) => this.handleError(error);
    }

    handleEventSocketOpen() {
        console.log('Event socket connected');
        this.connected = true;
        this.onConnected?.();
    }

    handleEventMessage(event) {
        const message = JSON.parse(event.data);
        console.log('Event message:', message);
        console.log('Message keys:', Object.keys(message));

        const type = message.type; // Server uses 'type' not '$type'

        // Handle initial connection success message
        if (type === 'Handshake.ConnectSuccessMessage') {
            console.log('Connection handshake complete');
            return;
        }

        // Handle game started notification
        if (type === 'Gabong.GameStartedNotification') {
            console.log('Game started notification received');
            return;
        }

        // Handle round started notification
        if (type === 'Gabong.RoundStartedNotification') {
            console.log('Round started, extracting playerViewOfGame');
            this.onRoundStarted?.(message);
            if (message.playerViewOfGame) {
                console.log('Sending playerViewOfGame to game state handler');
                this.onGameState?.(message.playerViewOfGame);
            }
            return;
        }

        // Handle PlayerViewOfGame event (sent separately after actions)
        if (type === 'Gabong.PlayerViewOfGame') {
            console.log('Received PlayerViewOfGame event, updating game state');
            this.onGameState?.(message);
            return;
        }

        // Handle other notifications
        if (type === 'Gabong.PlayerPutCardNotification') {
            this.onPlayerPutCard?.(message);
        } else if (type === 'Gabong.PlayerDrewCardNotification') {
            this.onPlayerDrewCard?.(message);
        } else if (type === 'Gabong.PlayerDrewPenaltyCardNotification') {
            this.onPlayerDrewPenaltyCard?.(message);
        } else if (type === 'Gabong.PlayerLostTheirTurnNotification') {
            this.onPlayerLostTheirTurn?.(message);
        } else if (type === 'Gabong.RoundEndedNotification') {
            this.onRoundEnded?.(message);
        } else if (type === 'Gabong.GameEndedNotification') {
            this.onGameEnded?.(message);
        } else if (message.cards && message.players) {
            // Direct PlayerViewOfGame (fallback for messages without type)
            console.log('Received direct PlayerViewOfGame (no type field)');
            this.onGameState?.(message);
        }
    }

    handleResponse(response) {
        const type = response.$type;

        if (type === 'PlayerViewOfGame') {
            if (response.error) {
                this.onError?.(response.error);
            } else {
                this.onGameState?.(response);
            }
        }
    }

    handleError(error) {
        console.error('WebSocket error:', error);
        this.onError?.('Connection error occurred');
    }

    handleDisconnect() {
        console.log('Disconnected from server');
        this.connected = false;
    }

    // Set player ID (called after we discover it from game state)
    setPlayerId(playerId) {
        this.playerId = playerId;
        console.log('Client playerId set to:', playerId);
    }

    // Game actions
    async putCard(card, newSuit = null) {
        if (!this.actionSocket || this.actionSocket.readyState !== WebSocket.OPEN) {
            throw new Error('Not connected');
        }
        if (!this.playerId) {
            throw new Error('Player ID not set');
        }

        const request = {
            type: 'Gabong.PutCardRequest',
            playerId: this.playerId,
            card: card,
            newSuit: newSuit
        };

        console.log('Sending putCard request:', request);
        this.actionSocket.send(JSON.stringify(request));
    }

    async drawCard() {
        if (!this.actionSocket || this.actionSocket.readyState !== WebSocket.OPEN) {
            throw new Error('Not connected');
        }
        if (!this.playerId) {
            throw new Error('Player ID not set');
        }

        const request = {
            type: 'Gabong.DrawCardRequest',
            playerId: this.playerId
        };

        console.log('Sending drawCard request:', request);
        this.actionSocket.send(JSON.stringify(request));
    }

    async pass() {
        if (!this.actionSocket || this.actionSocket.readyState !== WebSocket.OPEN) {
            throw new Error('Not connected');
        }
        if (!this.playerId) {
            throw new Error('Player ID not set');
        }

        const request = {
            type: 'Gabong.PassRequest',
            playerId: this.playerId
        };

        console.log('Sending pass request:', request);
        this.actionSocket.send(JSON.stringify(request));
    }

    async playGabong() {
        if (!this.actionSocket || this.actionSocket.readyState !== WebSocket.OPEN) {
            throw new Error('Not connected');
        }
        if (!this.playerId) {
            throw new Error('Player ID not set');
        }

        const request = {
            type: 'Gabong.PlayGabongRequest',
            playerId: this.playerId
        };

        console.log('Sending playGabong request:', request);
        this.actionSocket.send(JSON.stringify(request));
    }

    async playBonga() {
        if (!this.actionSocket || this.actionSocket.readyState !== WebSocket.OPEN) {
            throw new Error('Not connected');
        }
        if (!this.playerId) {
            throw new Error('Player ID not set');
        }

        const request = {
            type: 'Gabong.PlayBongaRequest',
            playerId: this.playerId
        };

        console.log('Sending playBonga request:', request);
        this.actionSocket.send(JSON.stringify(request));
    }

    async startGame() {
        if (!this.actionSocket || this.actionSocket.readyState !== WebSocket.OPEN) {
            throw new Error('Not connected');
        }

        // NewRoundRequest doesn't require playerId - it's a game-level command
        const request = {
            type: 'Gabong.NewRoundRequest'
        };

        // Include playerId if available (but don't require it)
        if (this.playerId) {
            request.playerId = this.playerId;
        }

        console.log('Sending startGame request:', request);
        this.actionSocket.send(JSON.stringify(request));
    }

    disconnect() {
        if (this.actionSocket) {
            this.actionSocket.close();
            this.actionSocket = null;
        }
        if (this.eventSocket) {
            this.eventSocket.close();
            this.eventSocket = null;
        }
        this.connected = false;
    }
}
