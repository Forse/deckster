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
    private playerPositions: Map<string, number> = new Map(); // Maps playerId to position (0-3)
    private playerNames: Map<string, string> = new Map(); // Maps playerId to player name

    private passingPhase: boolean = false;
    private myTurn: boolean = false;
    private currentTrickNumber: number = 0;
    private currentRoundNumber: number = 1;
    private queuedCardPlays: Array<{playerId: string, card: any}> = [];

    constructor(scene: CardScene, ui: GameUI) {
        this.scene = scene;
        this.ui = ui;

        // Setup scene card click handler
        this.scene.onCardClick = this.handleCardClick.bind(this);
    }

    public async createGame(serverUrl: string, playerName: string): Promise<string> {
        try {
            console.log('Creating new game...');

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
                credentials: 'include'
            });

            console.log('Login response status:', loginResponse.status);

            if (!loginResponse.ok) {
                const errorText = await loginResponse.text();
                console.error('Login failed:', errorText);
                throw new Error(`Authentication failed: ${loginResponse.status} ${loginResponse.statusText}`);
            }

            await loginResponse.json();
            console.log('Authenticated successfully');

            // Create the game
            console.log('Creating Hearts game...');
            const createResponse = await fetch(`${httpUrl}/hearts/create`, {
                method: 'POST',
                credentials: 'include'
            });

            if (!createResponse.ok) {
                const errorText = await createResponse.text();
                throw new Error(`Failed to create game: ${createResponse.status} ${createResponse.statusText}\n${errorText}`);
            }

            const gameInfo = await createResponse.json();
            console.log('Game created:', gameInfo);

            return gameInfo.id;
        } catch (error) {
            console.error('Error creating game:', error);
            throw error;
        }
    }

    public async connect(serverUrl: string, playerId: string, playerName: string, gameId: string): Promise<void> {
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

            // Use the authenticated user's ID, not the passed-in playerId
            this.playerId = userData.id;
            this.playerNames.set(this.playerId, playerName); // Track our own name
            console.log('Using player ID from auth:', this.playerId);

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

            // Add logging to notification socket BEFORE creating client
            console.log('Setting up notification socket logging...');
            notificationSocket.addEventListener('message', (event) => {
                console.log('📨 RAW notification received:', event.data);
            });

            // Create Hearts client
            console.log('Creating Hearts client...');
            this.client = new HeartsClientImpl(actionSocket, notificationSocket);
            console.log('Hearts client created');

            // Setup event handlers
            console.log('Setting up event handlers...');
            this.setupEventHandlers();
            console.log('Event handlers set up');

            // Hide connection panel
            console.log('Hiding connection panel and showing game UI...');
            this.ui.hideConnectionPanel();
            this.ui.setStatus('Connected to game. Waiting for game to start...');
            this.ui.showMessage('Connected to Hearts game!');
            console.log('Connection complete. Waiting for game events...');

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

                    // Check for ConnectionId (capital C) - this is what the server sends in HelloSuccessMessage
                    if (data.ConnectionId || data.connectionId) {
                        const connectionId = data.ConnectionId || data.connectionId;
                        socket.removeEventListener('message', messageHandler);
                        console.log('Extracted connection ID:', connectionId);
                        resolve(connectionId);
                    } else if (data.ErrorMessage || data.errorMessage) {
                        // Server sent an error
                        const errorMsg = data.ErrorMessage || data.errorMessage;
                        console.error('Server error:', errorMsg);
                        reject(new Error('Server error: ' + errorMsg));
                    } else {
                        console.error('Message does not contain ConnectionId:', data);
                        reject(new Error('No ConnectionId in response. Received: ' + JSON.stringify(data)));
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
        if (!this.client) {
            console.error('Cannot setup event handlers: client is null');
            return;
        }

        console.log('Registering GameStarted handler...');
        this.client.onGameStarted((data) => {
            console.log('🎮 Game started event received!', data);
            this.ui.showMessage('Game started!');
            this.ui.setStatus('Game in progress');
            this.ui.showDevLog(); // Show developer log when game starts

            if (data.playerViewOfGame) {
                this.updateGameState(data.playerViewOfGame);
            }
        });

        console.log('Registering PassingPhaseStarted handler...');
        this.client.onPassingPhaseStarted((data) => {
            console.log('🎴 Passing phase started event received!', data);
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

        console.log('Registering ItsYourTurn handler...');
        this.client.onItsYourTurn((data) => {
            console.log('✋ Your turn event received!');
            console.log('  - Setting myTurn = true');
            console.log('  - Is animating:', this.scene.isAnimating());
            this.myTurn = true;
            this.ui.showMessage('Your turn!');
            this.ui.setStatus('Your turn - select a card to play');
            this.ui.updateGameInfo({ isMyTurn: true });

            if (data.playerViewOfGame) {
                this.updateGameState(data.playerViewOfGame);
            }
            console.log('  - After updateGameState, myTurn =', this.myTurn);
        });

        this.client.onItsPlayersTurn((data) => {
            console.log("It's another player's turn:", data);
            console.log("My player ID:", this.playerId);
            console.log("Turn player ID:", data.playerId);

            // Only set myTurn to false if it's NOT our turn
            if (data.playerId !== this.playerId) {
                this.myTurn = false;
                this.ui.updateGameInfo({ isMyTurn: false });
                this.ui.setStatus('Waiting for other players...');
            } else {
                console.log("Received ItsPlayersTurn for my own ID - this might be a server notification about me playing");
            }
        });

        this.client.onPlayerPlayedCard(async (data) => {
            console.log('🃏 PlayerPlayedCard notification:', data);

            // Skip if this is our own card - playCard will handle everything
            if (data.playerId === this.playerId) {
                console.log('✅ Skipping notification for our own card - already handled by playCard');
                return;
            }

            // If trick animation is running, queue this notification
            if (this.scene.isAnimatingTrick) {
                console.log('⏸️ Trick animation in progress - queuing card play');
                this.queuedCardPlays.push({ playerId: data.playerId, card: data.card });
                return;
            }

            // Process the card play immediately
            await this.processCardPlay(data.playerId, data.card);
        });

        this.client.onTrickCompleted(async (data) => {
            console.log('Trick completed:', data);

            // Find the winning card
            const winningPlay = data.trickCards.find(tc => tc.playerId === data.winnerId);
            const winningCardStr = winningPlay ? this.formatCard(winningPlay.card) : 'Unknown';

            // Log trick result
            this.ui.logTrickResult(data.winnerName, winningCardStr, data.points);

            this.ui.showMessage(
                `${data.winnerName || 'Player'} won the trick! (+${data.points} points)`
            );

            // Get winner's position
            const winnerPosition = this.playerPositions.get(data.winnerId) ?? 0;
            console.log(`Winner ${data.winnerName} (ID: ${data.winnerId}) is at position ${winnerPosition}`);

            // Animate cards to winner (animation handles disposal internally)
            await this.scene.animateTrickToWinner(winnerPosition, 1500);

            // Process any queued card plays that arrived during animation
            await this.processQueuedCardPlays();
        });

        this.client.onRoundEnded((data) => {
            console.log('Round ended:', data);
            let message = 'Round ended!';

            if (data.moonShooterName) {
                message = `${data.moonShooterName} shot the moon!`;
            }

            // Log round end
            this.ui.logRoundEnd(this.currentRoundNumber);

            // Reset trick counter for next round
            this.currentTrickNumber = 0;
            this.currentRoundNumber++;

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

    private async updateGameState(state: PlayerViewOfGame): Promise<void> {
        console.log('🔄 Updating game state:', state);
        console.log('  - Round:', state.roundNumber);
        console.log('  - Cards in state:', state.cards?.length || 0);
        console.log('  - Is animating:', this.scene.isAnimating());
        console.log('  - Current trick cards:', this.scene.currentTrickCards.length);
        console.log('  - Player cards before update:', this.scene.playerCards.length);

        // Sync passing phase with server state
        // If hasPassed is true OR passDirection is None, we're not in passing phase
        const shouldBeInPassingPhase = !state.hasPassed && state.passDirection !== PassDirection.None;
        if (this.passingPhase !== shouldBeInPassingPhase) {
            console.log(`  - Syncing passingPhase: ${this.passingPhase} -> ${shouldBeInPassingPhase}`);
            this.passingPhase = shouldBeInPassingPhase;
        }

        // Sync myTurn with server state
        if (this.myTurn !== state.isMyTurn) {
            console.log(`  - Syncing myTurn: ${this.myTurn} -> ${state.isMyTurn}`);
            this.myTurn = state.isMyTurn;
        }

        // Update UI
        this.ui.updateGameInfo({
            roundNumber: state.roundNumber,
            playerScore: state.roundScore,
            totalScore: state.totalScore,
            isMyTurn: state.isMyTurn,
        });

        // Update cards in hand
        if (state.cards) {
            console.log('  ➡️ Adding', state.cards.length, 'cards to player hand');
            await this.scene.addPlayerCards(state.cards);
            console.log('  ✅ Cards added. Player cards after update:', this.scene.playerCards.length);
        } else {
            console.log('  ⚠️ No cards in state to add');
        }

        // Update opponent cards and track player positions
        if (state.otherPlayers) {
            // Current player is always position 0
            this.playerPositions.set(this.playerId, 0);

            state.otherPlayers.forEach((player, index) => {
                // Opponent positions: 1 (left/west), 2 (across/north), 3 (right/east)
                this.playerPositions.set(player.playerId, index + 1);
                this.playerNames.set(player.playerId, player.name);

                this.scene.updateOpponentCards(
                    player.playerId,
                    player.numberOfCards,
                    index,
                    player.name // Pass the player name
                );
            });
        }

        // Update current trick
        // DON'T clear or rebuild the trick during animations
        // The onTrickCompleted handler is responsible for clearing tricks
        // We only need to sync if we're out of sync (shouldn't happen normally)
        if (this.scene.isAnimating()) {
            console.log('Skipping trick update - animation in progress');
            return;
        }

        // If there's a mismatch between state and scene, sync it
        // This handles edge cases like reconnection or state recovery
        if (state.currentTrick) {
            const stateTrickCount = state.currentTrick.length;
            const sceneTrickCount = this.scene.currentTrickCards.length;

            if (stateTrickCount !== sceneTrickCount) {
                console.log(`Trick count mismatch: state=${stateTrickCount}, scene=${sceneTrickCount}. Resyncing...`);
                this.scene.clearTrick();
                for (const cardPlay of state.currentTrick) {
                    const playerPosition = this.playerPositions.get(cardPlay.playerId) ?? 0;
                    await this.scene.addTrickCard(cardPlay.card, playerPosition);
                }
            }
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
        console.log('🖱️ Card clicked:', card.card);
        console.log('  - Passing phase:', this.passingPhase);
        console.log('  - My turn:', this.myTurn);
        console.log('  - Is animating trick:', this.scene.isAnimatingTrick);
        console.log('  - Is animating card play:', this.scene.isAnimating());

        // Block input during trick animations
        if (this.scene.isAnimatingTrick) {
            console.log('⏸️ Cannot play card - trick animation in progress');
            this.ui.showMessage('Please wait for animation to complete', 1500);
            return;
        }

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
        } else {
            console.log('Not my turn or not in correct phase');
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
            console.log('Playing card:', card);
            console.log('Player ID:', this.playerId);
            console.log('My turn:', this.myTurn);

            // Find and save the Card3D object BEFORE sending to server
            // This prevents race conditions where updateGameState clears playerCards
            // before we can animate the card
            const card3D = this.scene.playerCards.find(
                c => c.card.rank === card.rank && c.card.suit === card.suit
            );

            if (!card3D) {
                console.error('Card3D not found in playerCards before sending to server!');
                this.ui.showMessage('Error: Card not found');
                return;
            }

            // Detect if this is the start of a new trick
            if (this.scene.currentTrickCards.length === 0) {
                this.currentTrickNumber++;
                this.ui.logNewTrick(this.currentTrickNumber);
            }

            // Log our own card play BEFORE sending to server
            // This ensures it appears in the correct order in the dev log
            const playerName = this.playerNames.get(this.playerId) ?? 'You';
            const cardStr = this.formatCard(card);
            this.ui.logCardPlay(playerName, cardStr);

            const response = await this.client.playCard({
                playerId: this.playerId,
                card: card,
            });

            console.log('Play card response:', response);

            if (response.hasError) {
                this.ui.showMessage(`Error: ${response.error}`);
            } else {
                this.myTurn = false;

                // Animate using the saved Card3D reference
                // This works even if playerCards has been cleared by updateGameState
                await this.scene.playCardWithAnimation(card, 0, card3D); // Pass the saved Card3D
                this.ui.setStatus('Waiting for other players...');
                await this.updateGameState(response);
            }
        } catch (error) {
            console.error('Error playing card:', error);
            this.ui.showMessage('Failed to play card');
        }
    }

    private async processCardPlay(playerId: string, card: any): Promise<void> {
        // Detect if this is the start of a new trick (no cards on table)
        if (this.scene.currentTrickCards.length === 0) {
            this.currentTrickNumber++;
            this.ui.logNewTrick(this.currentTrickNumber);
        }

        // Get player name and format card
        const playerName = this.playerNames.get(playerId) ?? 'Unknown';
        const cardStr = this.formatCard(card);

        // Log to dev console
        this.ui.logCardPlay(playerName, cardStr);

        // Get player's position in the scene
        const playerPosition = this.playerPositions.get(playerId) ?? 0;
        console.log(`Player ${playerId} at position ${playerPosition} played card:`, card);

        // Add the played card to the trick at the correct position
        await this.scene.addTrickCard(card, playerPosition);
    }

    private async processQueuedCardPlays(): Promise<void> {
        if (this.queuedCardPlays.length === 0) {
            return;
        }

        console.log(`▶️ Processing ${this.queuedCardPlays.length} queued card play(s)`);

        // Process all queued plays in order
        while (this.queuedCardPlays.length > 0) {
            const queued = this.queuedCardPlays.shift()!;
            await this.processCardPlay(queued.playerId, queued.card);
        }
    }

    private formatCard(card: Card): string {
        const rankNames: { [key: number]: string } = {
            1: 'A', 11: 'J', 12: 'Q', 13: 'K'
        };
        const rank = rankNames[card.rank] || card.rank.toString();

        const suitSymbols: { [key: string]: string } = {
            'Hearts': '♥',
            'Diamonds': '♦',
            'Clubs': '♣',
            'Spades': '♠'
        };
        const suit = suitSymbols[card.suit] || card.suit;

        return `${rank}${suit}`;
    }
}
