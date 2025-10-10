/**
 * Deckster Web Client
 * Implements the dual WebSocket communication pattern for Deckster
 */

export class DecksterClient {
    constructor(baseUrl, token) {
        this.baseUrl = baseUrl;
        this.token = token;
    }

    /**
     * Login or register a user
     */
    static async loginOrRegister(baseUrl, username, password) {
        const response = await fetch(`${baseUrl}/login`, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
            },
            body: JSON.stringify({
                username: username,
                password: password
            })
        });

        if (!response.ok) {
            const body = await response.text();
            throw new Error(`Authentication failed: ${response.status} ${response.statusText}\n${body}`);
        }

        const userData = await response.json();
        return new DecksterClient(baseUrl, userData.accessToken);
    }

    /**
     * Create a new game
     */
    async createGame(gameType, gameName) {
        const response = await fetch(`${this.baseUrl}/${gameType}/create/${gameName}`, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'Authorization': `Bearer ${this.token}`
            }
        });

        if (!response.ok) {
            const body = await response.text();
            throw new Error(`Could not create game: ${response.status} ${response.statusText}\n${body}`);
        }

        return await response.json();
    }

    /**
     * Join an existing game as a player
     */
    async joinGame(gameType, gameName) {
        return await this._connectToGame('join', gameType, gameName);
    }

    /**
     * Join an existing game as a spectator
     */
    async spectateGame(gameType, gameName) {
        return await this._connectToGame('spectate', gameType, gameName);
    }

    /**
     * Create and join a game
     */
    async createAndJoin(gameType, gameName) {
        await this.createGame(gameType, gameName);
        return await this.joinGame(gameType, gameName);
    }

    /**
     * Internal method to connect to a game via WebSocket
     */
    async _connectToGame(mode, gameType, gameName) {
        const wsBaseUrl = this.baseUrl.replace('http://', 'ws://').replace('https://', 'wss://');
        const joinUrl = `${wsBaseUrl}/${gameType}/${mode}/${gameName}?access_token=${this.token}`;

        // Step 1: Connect action socket and get hello message
        const actionSocket = new WebSocket(joinUrl);

        const helloMessage = await new Promise((resolve, reject) => {
            actionSocket.onmessage = (event) => {
                const message = JSON.parse(event.data);
                resolve(message);
            };

            actionSocket.onerror = (error) => {
                reject(new Error(`WebSocket error: ${error}`));
            };
        });

        console.log(`Got ${mode} message:`, helloMessage);

        if (helloMessage.type === 'Handshake.ConnectFailureMessage') {
            actionSocket.close();
            throw new Error(`${mode} failed: ${helloMessage.errorMessage}`);
        }

        if (helloMessage.type !== 'Handshake.HelloSuccessMessage') {
            actionSocket.close();
            throw new Error(`Unexpected message type: ${helloMessage.type}`);
        }

        // Step 2: Connect notification socket with connection ID
        const finishUrl = `${wsBaseUrl}/${gameType}/${mode}/${helloMessage.connectionId}/finish?access_token=${this.token}`;
        const notificationSocket = new WebSocket(finishUrl);

        const finishMessage = await new Promise((resolve, reject) => {
            notificationSocket.onmessage = (event) => {
                const message = JSON.parse(event.data);
                resolve(message);
            };

            notificationSocket.onerror = (error) => {
                reject(new Error(`WebSocket error: ${error}`));
            };
        });

        console.log('Got finish message:', finishMessage);

        if (finishMessage.type === 'Handshake.ConnectFailureMessage') {
            actionSocket.close();
            notificationSocket.close();
            throw new Error(`Finish ${mode} failed: ${finishMessage.errorMessage}`);
        }

        if (finishMessage.type !== 'Handshake.ConnectSuccessMessage') {
            actionSocket.close();
            notificationSocket.close();
            throw new Error(`Unexpected finish message type: ${finishMessage.type}`);
        }

        console.log('Successfully connected!');

        return new GameClient(actionSocket, notificationSocket, helloMessage.player, gameType);
    }
}

/**
 * Game Client - manages communication with a specific game
 */
export class GameClient {
    constructor(actionSocket, notificationSocket, playerData, gameType) {
        this.actionSocket = actionSocket;
        this.notificationSocket = notificationSocket;
        this.playerData = playerData;
        this.gameType = gameType;
        this.isConnected = true;

        this.onDisconnected = null;
        this.onNotification = null;

        this._pendingRequests = new Map();
        this._requestId = 0;

        this._setupSockets();
    }

    _setupSockets() {
        // Handle action socket responses
        this.actionSocket.onmessage = (event) => {
            const response = JSON.parse(event.data);
            console.log('Action response:', response);

            // For now, resolve all pending requests (simple implementation)
            const pending = Array.from(this._pendingRequests.values());
            this._pendingRequests.clear();
            pending.forEach(resolve => resolve(response));
        };

        this.actionSocket.onclose = (event) => {
            console.log('Action socket closed:', event.code, event.reason);
            this.isConnected = false;
            if (this.onDisconnected) {
                this.onDisconnected(event.reason || 'Connection closed');
            }
        };

        this.actionSocket.onerror = (error) => {
            console.error('Action socket error:', error);
        };

        // Handle notification socket
        this.notificationSocket.onmessage = (event) => {
            const notification = JSON.parse(event.data);
            console.log('Notification:', notification);

            if (this.onNotification) {
                this.onNotification(notification);
            }
        };

        this.notificationSocket.onclose = (event) => {
            console.log('Notification socket closed:', event.code, event.reason);
            this.isConnected = false;
            if (this.onDisconnected && event.reason !== 'Client disconnected') {
                this.onDisconnected(event.reason || 'Connection closed');
            }
        };

        this.notificationSocket.onerror = (error) => {
            console.error('Notification socket error:', error);
        };
    }

    /**
     * Send a request and wait for response
     */
    async sendRequest(request) {
        if (!this.isConnected) {
            throw new Error('Not connected');
        }

        return new Promise((resolve, reject) => {
            const requestId = this._requestId++;
            this._pendingRequests.set(requestId, resolve);

            try {
                this.actionSocket.send(JSON.stringify(request));
            } catch (error) {
                this._pendingRequests.delete(requestId);
                reject(error);
            }

            // Timeout after 30 seconds
            setTimeout(() => {
                if (this._pendingRequests.has(requestId)) {
                    this._pendingRequests.delete(requestId);
                    reject(new Error('Request timeout'));
                }
            }, 30000);
        });
    }

    /**
     * Disconnect from the game
     */
    async disconnect() {
        if (!this.isConnected) {
            return;
        }

        this.isConnected = false;

        // Client-initiated disconnect: close action socket first
        if (this.actionSocket.readyState === WebSocket.OPEN) {
            this.actionSocket.close(1000, 'Client disconnected');
        }

        // Wait a bit then close notification socket
        setTimeout(() => {
            if (this.notificationSocket.readyState === WebSocket.OPEN) {
                this.notificationSocket.close(1000, 'Client disconnected');
            }
        }, 100);
    }
}

/**
 * ChatRoom-specific client
 */
export class ChatRoomClient extends GameClient {
    constructor(actionSocket, notificationSocket, playerData) {
        super(actionSocket, notificationSocket, playerData, 'chatroom');
        this.onPlayerSaid = null;

        // Override notification handler
        const baseOnNotification = this.onNotification;
        this.onNotification = (notification) => {
            if (notification.type === 'ChatRoom.ChatNotification' && this.onPlayerSaid) {
                this.onPlayerSaid(notification);
            }
            if (baseOnNotification) {
                baseOnNotification(notification);
            }
        };
    }

    /**
     * Send a chat message
     */
    async chat(message) {
        const request = {
            type: 'ChatRoom.SendChatRequest',
            playerId: this.playerData.id,
            message: message
        };

        return await this.sendRequest(request);
    }
}

/**
 * Factory methods for specific game types
 */
export const GameClientFactory = {
    chatroom: (actionSocket, notificationSocket, playerData) =>
        new ChatRoomClient(actionSocket, notificationSocket, playerData),

    // Add more game-specific clients here as needed
    default: (actionSocket, notificationSocket, playerData, gameType) =>
        new GameClient(actionSocket, notificationSocket, playerData, gameType)
};

// Override the game client creation in DecksterClient
const originalConnect = DecksterClient.prototype._connectToGame;
DecksterClient.prototype._connectToGame = async function(mode, gameType, gameName) {
    const wsBaseUrl = this.baseUrl.replace('http://', 'ws://').replace('https://', 'wss://');
    const joinUrl = `${wsBaseUrl}/${gameType}/${mode}/${gameName}?access_token=${this.token}`;

    const actionSocket = new WebSocket(joinUrl);

    const helloMessage = await new Promise((resolve, reject) => {
        actionSocket.onmessage = (event) => {
            const message = JSON.parse(event.data);
            resolve(message);
        };

        actionSocket.onerror = (error) => {
            reject(new Error(`WebSocket error: ${error}`));
        };
    });

    console.log(`Got ${mode} message:`, helloMessage);

    if (helloMessage.type === 'Handshake.ConnectFailureMessage') {
        actionSocket.close();
        throw new Error(`${mode} failed: ${helloMessage.errorMessage}`);
    }

    if (helloMessage.type !== 'Handshake.HelloSuccessMessage') {
        actionSocket.close();
        throw new Error(`Unexpected message type: ${helloMessage.type}`);
    }

    const finishUrl = `${wsBaseUrl}/${gameType}/${mode}/${helloMessage.connectionId}/finish?access_token=${this.token}`;
    const notificationSocket = new WebSocket(finishUrl);

    const finishMessage = await new Promise((resolve, reject) => {
        notificationSocket.onmessage = (event) => {
            const message = JSON.parse(event.data);
            resolve(message);
        };

        notificationSocket.onerror = (error) => {
            reject(new Error(`WebSocket error: ${error}`));
        };
    });

    console.log('Got finish message:', finishMessage);

    if (finishMessage.type === 'Handshake.ConnectFailureMessage') {
        actionSocket.close();
        notificationSocket.close();
        throw new Error(`Finish ${mode} failed: ${finishMessage.errorMessage}`);
    }

    if (finishMessage.type !== 'Handshake.ConnectSuccessMessage') {
        actionSocket.close();
        notificationSocket.close();
        throw new Error(`Unexpected finish message type: ${finishMessage.type}`);
    }

    console.log('Successfully connected!');

    // Use factory to create appropriate client type
    const factory = GameClientFactory[gameType] || GameClientFactory.default;
    return factory(actionSocket, notificationSocket, helloMessage.player, gameType);
};
