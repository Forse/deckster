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

        // Handle responses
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

        const type = message.$type;

        if (type === 'RoundStartedNotification') {
            this.playerId = message.playerViewOfGame?.players?.find(p => p.id === this.playerId)?.id || null;
            this.onRoundStarted?.(message);
            if (message.playerViewOfGame) {
                this.onGameState?.(message.playerViewOfGame);
            }
        } else if (type === 'PlayerPutCardNotification') {
            this.onPlayerPutCard?.(message);
        } else if (type === 'PlayerDrewCardNotification') {
            this.onPlayerDrewCard?.(message);
        } else if (type === 'PlayerDrewPenaltyCardNotification') {
            this.onPlayerDrewPenaltyCard?.(message);
        } else if (type === 'PlayerLostTheirTurnNotification') {
            this.onPlayerLostTheirTurn?.(message);
        } else if (type === 'RoundEndedNotification') {
            this.onRoundEnded?.(message);
        } else if (type === 'GameEndedNotification') {
            this.onGameEnded?.(message);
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

    // Game actions
    async putCard(card, newSuit = null) {
        if (!this.actionSocket || this.actionSocket.readyState !== WebSocket.OPEN) {
            throw new Error('Not connected');
        }

        const request = {
            $type: 'PutCardRequest',
            card: card,
            newSuit: newSuit
        };

        this.actionSocket.send(JSON.stringify(request));
    }

    async drawCard() {
        if (!this.actionSocket || this.actionSocket.readyState !== WebSocket.OPEN) {
            throw new Error('Not connected');
        }

        const request = {
            $type: 'DrawCardRequest'
        };

        this.actionSocket.send(JSON.stringify(request));
    }

    async pass() {
        if (!this.actionSocket || this.actionSocket.readyState !== WebSocket.OPEN) {
            throw new Error('Not connected');
        }

        const request = {
            $type: 'PassRequest'
        };

        this.actionSocket.send(JSON.stringify(request));
    }

    async playGabong() {
        if (!this.actionSocket || this.actionSocket.readyState !== WebSocket.OPEN) {
            throw new Error('Not connected');
        }

        const request = {
            $type: 'PlayGabongRequest'
        };

        this.actionSocket.send(JSON.stringify(request));
    }

    async playBonga() {
        if (!this.actionSocket || this.actionSocket.readyState !== WebSocket.OPEN) {
            throw new Error('Not connected');
        }

        const request = {
            $type: 'PlayBongaRequest'
        };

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
