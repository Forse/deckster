import { HeartsClientImpl } from '@generated/hearts/HeartsClient';
import { Card, PassDirection, PlayerViewOfGame } from '@generated/hearts/types';
import { CardScene } from '../graphics/CardScene';
import { GameUI } from '../ui/GameUI';
import { Card3D } from '../graphics/Card3D';

export class HeartsGame {
    private client?: HeartsClientImpl;
    private scene: CardScene;
    private ui: GameUI;
    private playerId: string = '';

    private passingPhase: boolean = false;
    private myTurn: boolean = false;

    constructor(scene: CardScene, ui: GameUI) {
        this.scene = scene;
        this.ui = ui;

        // Setup scene card click handler
        this.scene.onCardClick = this.handleCardClick.bind(this);
    }

    public async connect(serverUrl: string, playerId: string, playerName: string, gameId: string): Promise<void> {
        this.playerId = playerId;

        try {
            console.log('Starting connection process...');
            this.ui.setConnectionStatus('Authenticating...');
            this.ui.setConnectButtonEnabled(false);

            // First, authenticate to get access token
            const httpUrl = serverUrl.replace('ws://', 'http://').replace('wss://', 'https://');
            console.log('Authenticating with:', httpUrl + '/login');

            const loginResponse = await fetch(`${httpUrl}/login`, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                },
                body: JSON.stringify({
                    username: playerName,
                    password: 'default-password'
                }),
                credentials: 'include' // Important for cookies
            });

            console.log('Login response status:', loginResponse.status);

            if (!loginResponse.ok) {
                const errorText = await loginResponse.text();
                console.error('Login failed:', errorText);
                throw new Error(`Authentication failed: ${loginResponse.status} ${loginResponse.statusText}\n${errorText}`);
            }

            const userData = await loginResponse.json();
            console.log('Authenticated successfully:', userData);
            const accessToken = userData.accessToken;

            this.ui.setConnectionStatus('Authenticated. Connecting to game...');
            console.log('Attempting to connect to game:', gameId);

            // Create WebSocket connections with proper URL pattern
            const actionSocketUrl = `${serverUrl}/hearts/join/${encodeURIComponent(gameId)}`;
            console.log('Connecting action socket to:', actionSocketUrl);
            const actionSocket = new WebSocket(actionSocketUrl);

            await this.waitForSocketOpen(actionSocket);
            console.log('Action socket connected');
            this.ui.setConnectionStatus('Action socket connected. Waiting for connection ID...');

            // Get connection ID from the first message
            console.log('Waiting for connection ID...');
            const connectionId = await this.getConnectionId(actionSocket);
            console.log('Received connection ID:', connectionId);

            this.ui.setConnectionStatus('Establishing notification socket...');

            // After action socket is connected, establish notification socket
            const notificationSocketUrl = `${serverUrl}/hearts/join/${connectionId}/finish`;
            console.log('Connecting notification socket to:', notificationSocketUrl);
            const notificationSocket = new WebSocket(notificationSocketUrl);

            await this.waitForSocketOpen(notificationSocket);
            console.log('Notification socket connected');
            this.ui.setConnectionStatus('Connected!');

            // Create Hearts client
            this.client = new HeartsClientImpl(actionSocket, notificationSocket);

            // Setup event handlers
            this.setupEventHandlers();

            // Hide connection panel
            this.ui.hideConnectionPanel();
            this.ui.setStatus('Connected to game');
            this.ui.showMessage('Connected to Hearts game!');

        } catch (error) {
            console.error('Connection error:', error);
            const errorMessage = error instanceof Error ? error.message : String(error);
            this.ui.setConnectionStatus(`Connection failed: ${errorMessage}`);
            this.ui.showMessage(`Connection failed: ${errorMessage}`, 10000);
            this.ui.setConnectButtonEnabled(true);
            throw error;
        }
    }

    private getConnectionId(socket: WebSocket): Promise<string> {
        return new Promise((resolve, reject) => {
            const timeout = setTimeout(() => {
                reject(new Error('Timeout waiting for connection ID (10 seconds). The game may not exist or you may not have permission to join.'));
            }, 10000);

            const messageHandler = (event: MessageEvent) => {
                console.log('Received message while waiting for connection ID:', event.data);
                clearTimeout(timeout);
                try {
                    const data = JSON.parse(event.data);
                    console.log('Parsed data:', data);

                    if (data.connectionId) {
                        socket.removeEventListener('message', messageHandler);
                        resolve(data.connectionId);
                    } else {
                        console.error('Message does not contain connectionId:', data);
                        reject(new Error('No connectionId in response. Received: ' + JSON.stringify(data)));
                    }
                } catch (error) {
                    console.error('Failed to parse message:', error, 'Raw data:', event.data);
                    reject(new Error('Failed to parse connection ID response: ' + event.data));
                }
            };

            socket.addEventListener('message', messageHandler);
        });
    }

    private waitForSocketOpen(socket: WebSocket): Promise<void> {
        return new Promise((resolve, reject) => {
            const timeout = setTimeout(() => {
                reject(new Error('Connection timeout - server not responding'));
            }, 10000);

            socket.onopen = () => {
                clearTimeout(timeout);
                resolve();
            };

            socket.onerror = (error) => {
                clearTimeout(timeout);
                console.error('WebSocket error:', error);
                console.error('Socket URL:', socket.url);
                console.error('Socket readyState:', socket.readyState);
                reject(new Error(`WebSocket connection failed. Make sure:\n1. Server is running on localhost:13992\n2. Game ID exists on server\n3. Check server logs for errors`));
            };

            socket.onclose = (event) => {
                if (!event.wasClean) {
                    clearTimeout(timeout);
                    reject(new Error(`Connection closed unexpectedly (code: ${event.code}, reason: ${event.reason || 'none'})`));
                }
            };
        });
    }

    private setupEventHandlers(): void {
        if (!this.client) return;

        this.client.onGameStarted((data) => {
            console.log('Game started:', data);
            this.ui.showMessage('Game started!');
            this.ui.setStatus('Game in progress');

            if (data.playerViewOfGame) {
                this.updateGameState(data.playerViewOfGame);
            }
        });

        this.client.onPassingPhaseStarted((data) => {
            console.log('Passing phase started:', data);
            this.passingPhase = true;
            const direction = this.getPassDirectionString(data.passDirection);
            this.ui.showMessage(`Pass 3 cards ${direction}`);
            this.ui.setStatus(`Select 3 cards to pass ${direction}`);
            this.ui.updateGameInfo({ passDirection: direction });
        });

        this.client.onAllPlayersPassed((data) => {
            console.log('All players passed:', data);
            this.passingPhase = false;
            this.scene.clearSelection();

            if (data.receivedCards && data.receivedCards.length > 0) {
                this.ui.showMessage(`Received ${data.receivedCards.length} cards`);
            }

            this.ui.setStatus('Cards passed. Waiting for round to start...');
        });

        this.client.onPlayerPassedCards((data) => {
            console.log('Player passed cards:', data);
        });

        this.client.onItsYourTurn((data) => {
            console.log('Your turn:', data);
            this.myTurn = true;
            this.ui.showMessage('Your turn!');
            this.ui.setStatus('Your turn - select a card to play');
            this.ui.updateGameInfo({ isMyTurn: true });

            if (data.playerViewOfGame) {
                this.updateGameState(data.playerViewOfGame);
            }
        });

        this.client.onItsPlayersTurn((data) => {
            console.log("It's another player's turn:", data);
            this.myTurn = false;
            this.ui.updateGameInfo({ isMyTurn: false });
            this.ui.setStatus('Waiting for other players...');
        });

        this.client.onPlayerPlayedCard((data) => {
            console.log('Player played card:', data);
            // Note: In production, you'd map playerId to position
            const playerPosition = 0; // Simplified
            this.scene.addTrickCard(data.card, playerPosition);
        });

        this.client.onTrickCompleted((data) => {
            console.log('Trick completed:', data);
            this.ui.showMessage(
                `${data.winnerName || 'Player'} won the trick! (+${data.points} points)`
            );

            // Clear trick after a delay
            setTimeout(() => {
                this.scene.clearTrick();
            }, 2000);
        });

        this.client.onRoundEnded((data) => {
            console.log('Round ended:', data);
            let message = 'Round ended!';

            if (data.moonShooterName) {
                message = `${data.moonShooterName} shot the moon!`;
            }

            this.ui.showMessage(message, 5000);
            this.ui.setStatus('Round ended. Waiting for next round...');

            if (data.scores) {
                console.log('Scores:', data.scores);
            }
        });

        this.client.onGameEnded((data) => {
            console.log('Game ended:', data);
            this.ui.showMessage(
                `Game Over! Winner: ${data.winnerName || 'Unknown'}`,
                10000
            );
            this.ui.setStatus('Game ended');
        });

        this.client.onHeartsWereBroken(() => {
            console.log('Hearts were broken');
            this.ui.showMessage('Hearts have been broken!');
        });
    }

    private updateGameState(state: PlayerViewOfGame): void {
        console.log('Updating game state:', state);

        // Update UI
        this.ui.updateGameInfo({
            roundNumber: state.roundNumber,
            playerScore: state.roundScore,
            totalScore: state.totalScore,
            isMyTurn: state.isMyTurn,
        });

        // Update cards in hand
        if (state.cards) {
            this.scene.addPlayerCards(state.cards);
        }

        // Update current trick
        if (state.currentTrick) {
            this.scene.clearTrick();
            state.currentTrick.forEach((cardPlay, index) => {
                this.scene.addTrickCard(cardPlay.card, index);
            });
        }
    }

    private getPassDirectionString(direction: PassDirection): string {
        switch (direction) {
            case PassDirection.Left:
                return 'Left';
            case PassDirection.Right:
                return 'Right';
            case PassDirection.Across:
                return 'Across';
            case PassDirection.None:
                return 'None';
            default:
                return 'Unknown';
        }
    }

    private async handleCardClick(card: Card3D): Promise<void> {
        if (this.passingPhase) {
            // Handle card passing
            const selectedCards = this.scene.getSelectedCards();

            if (selectedCards.length === 3) {
                this.ui.setStatus('Passing cards...');
                await this.passCards(selectedCards.map(c => c.card));
            }
        } else if (this.myTurn) {
            // Handle card playing
            this.ui.setStatus('Playing card...');
            await this.playCard(card.card);
        }
    }

    private async passCards(cards: Card[]): Promise<void> {
        if (!this.client) return;

        try {
            const response = await this.client.passCards({
                playerId: this.playerId,
                cards: cards,
            });

            console.log('Pass cards response:', response);

            if (response.hasError) {
                this.ui.showMessage(`Error: ${response.error}`);
                this.scene.clearSelection();
            } else {
                this.ui.showMessage('Cards passed!');
                this.ui.setStatus('Waiting for other players to pass...');

                // Remove passed cards from hand
                cards.forEach(card => this.scene.removePlayerCard(card));
                this.scene.clearSelection();
            }
        } catch (error) {
            console.error('Error passing cards:', error);
            this.ui.showMessage('Failed to pass cards');
            this.scene.clearSelection();
        }
    }

    private async playCard(card: Card): Promise<void> {
        if (!this.client) return;

        try {
            const response = await this.client.playCard({
                playerId: this.playerId,
                card: card,
            });

            console.log('Play card response:', response);

            if (response.hasError) {
                this.ui.showMessage(`Error: ${response.error}`);
            } else {
                this.myTurn = false;
                this.scene.removePlayerCard(card);
                this.scene.addTrickCard(card, 0); // Current player position
                this.ui.setStatus('Waiting for other players...');
                this.updateGameState(response);
            }
        } catch (error) {
            console.error('Error playing card:', error);
            this.ui.showMessage('Failed to play card');
        }
    }
}
