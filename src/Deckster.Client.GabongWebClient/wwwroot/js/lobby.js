// Lobby functionality for Gabong web client

class LobbyManager {
    constructor() {
        this.serverUrl = '';
        this.accessToken = '';
        this.playerName = '';
        this.connected = false;

        this.initializeElements();
        this.attachEventListeners();
        this.loadSavedSettings();
    }

    initializeElements() {
        this.playerNameInput = document.getElementById('player-name');
        this.serverUrlInput = document.getElementById('server-url');
        this.connectBtn = document.getElementById('connect-btn');
        this.connectionStatus = document.getElementById('connection-status');
        this.createGameBtn = document.getElementById('create-game-btn');
        this.gameNameInput = document.getElementById('game-name');
        this.refreshGamesBtn = document.getElementById('refresh-games-btn');
        this.gamesContainer = document.getElementById('games-container');
    }

    attachEventListeners() {
        this.connectBtn.addEventListener('click', () => this.handleConnect());
        this.createGameBtn.addEventListener('click', () => this.handleCreateGame());
        this.refreshGamesBtn.addEventListener('click', () => this.loadGames());

        // Allow Enter key to connect
        this.playerNameInput.addEventListener('keypress', (e) => {
            if (e.key === 'Enter') this.handleConnect();
        });
        this.serverUrlInput.addEventListener('keypress', (e) => {
            if (e.key === 'Enter') this.handleConnect();
        });
    }

    loadSavedSettings() {
        const savedName = localStorage.getItem('playerName');
        const savedUrl = localStorage.getItem('serverUrl');

        if (savedName) this.playerNameInput.value = savedName;
        if (savedUrl) this.serverUrlInput.value = savedUrl;
    }

    saveSettings() {
        localStorage.setItem('playerName', this.playerName);
        localStorage.setItem('serverUrl', this.serverUrl);
    }

    async handleConnect() {
        this.playerName = this.playerNameInput.value.trim();
        this.serverUrl = this.serverUrlInput.value.trim();

        if (!this.playerName) {
            alert('Please enter your name');
            return;
        }

        if (!this.serverUrl) {
            alert('Please enter server URL');
            return;
        }

        this.connectBtn.disabled = true;
        this.connectBtn.textContent = 'Connecting...';

        try {
            console.log('Attempting to connect to:', `${this.serverUrl}/login`);

            // Login or register
            const response = await fetch(`${this.serverUrl}/login`, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({
                    username: this.playerName,
                    password: 'password' // Simple auth for demo
                }),
                mode: 'cors', // Enable CORS
                credentials: 'include' // Include cookies for authentication
            });

            console.log('Response status:', response.status);

            if (response.ok) {
                const data = await response.json();
                console.log('Login successful, token:', data.accessToken?.substring(0, 20) + '...');
                this.accessToken = data.accessToken;
                this.connected = true;
                this.updateConnectionStatus(true);
                this.saveSettings();
                await this.loadGames();
            } else {
                const errorText = await response.text();
                throw new Error(`Login failed: ${response.status} - ${errorText}`);
            }
        } catch (error) {
            console.error('Connection error details:', error);

            let errorMessage = error.message;
            if (error.name === 'TypeError' && error.message.includes('fetch')) {
                errorMessage = `Network error: Cannot reach ${this.serverUrl}\n\n` +
                    `Possible causes:\n` +
                    `- Server is not running\n` +
                    `- Wrong URL (check http:// vs https://)\n` +
                    `- CORS not enabled on server\n` +
                    `- Firewall blocking connection\n\n` +
                    `Check browser console (F12) for details.`;
            }

            alert(`Failed to connect: ${errorMessage}`);
            this.updateConnectionStatus(false);
        } finally {
            this.connectBtn.disabled = false;
            this.connectBtn.textContent = 'Connect';
        }
    }

    updateConnectionStatus(connected) {
        this.connected = connected;
        if (connected) {
            this.connectionStatus.textContent = 'Connected';
            this.connectionStatus.className = 'status-connected';
            this.createGameBtn.disabled = false;
            this.refreshGamesBtn.disabled = false;
        } else {
            this.connectionStatus.textContent = 'Disconnected';
            this.connectionStatus.className = 'status-disconnected';
            this.createGameBtn.disabled = true;
            this.refreshGamesBtn.disabled = true;
        }
    }

    async loadGames() {
        if (!this.connected) return;

        this.refreshGamesBtn.disabled = true;
        this.refreshGamesBtn.textContent = 'Loading...';

        try {
            const response = await fetch(`${this.serverUrl}/gabong/games`, {
                credentials: 'include' // Use cookie-based auth
            });

            if (response.ok) {
                const games = await response.json();
                this.displayGames(games);
            } else {
                throw new Error(`Failed to load games: ${response.status}`);
            }
        } catch (error) {
            console.error('Error loading games:', error);
            this.gamesContainer.innerHTML = `<p class="info-text">Error loading games: ${error.message}</p>`;
        } finally {
            this.refreshGamesBtn.disabled = false;
            this.refreshGamesBtn.textContent = 'Refresh';
        }
    }

    displayGames(games) {
        if (!games || games.length === 0) {
            this.gamesContainer.innerHTML = '<p class="info-text">No games available. Create one!</p>';
            return;
        }

        this.gamesContainer.innerHTML = games.map(game => `
            <div class="game-item">
                <div class="game-item-info">
                    <h3>${this.escapeHtml(game.name)}</h3>
                    <p class="game-item-players">Players: ${game.players.length}/4</p>
                    <p>State: ${game.state || 'Waiting'}</p>
                </div>
                <button class="join-game-btn" data-game-name="${this.escapeHtml(game.name)}">Join</button>
            </div>
        `).join('');

        // Add event listeners to join buttons
        this.gamesContainer.querySelectorAll('.join-game-btn').forEach(button => {
            button.addEventListener('click', () => {
                const gameName = button.getAttribute('data-game-name');
                this.joinGame(gameName);
            });
        });
    }

    async handleCreateGame() {
        const gameName = this.gameNameInput.value.trim();

        this.createGameBtn.disabled = true;
        this.createGameBtn.textContent = 'Creating...';

        try {
            const endpoint = gameName
                ? `${this.serverUrl}/gabong/create/${encodeURIComponent(gameName)}`
                : `${this.serverUrl}/gabong/create`;

            const response = await fetch(endpoint, {
                method: 'POST',
                credentials: 'include' // Use cookie-based auth
            });

            if (response.ok) {
                const data = await response.json();
                // Join the newly created game
                this.joinGame(data.id);
            } else {
                const error = await response.text();
                throw new Error(error);
            }
        } catch (error) {
            console.error('Error creating game:', error);
            alert(`Failed to create game: ${error.message}`);
        } finally {
            this.createGameBtn.disabled = false;
            this.createGameBtn.textContent = 'Create Game';
        }
    }

    joinGame(gameName) {
        // Store connection info for the game page
        sessionStorage.setItem('serverUrl', this.serverUrl);
        sessionStorage.setItem('accessToken', this.accessToken);
        sessionStorage.setItem('playerName', this.playerName);
        sessionStorage.setItem('gameName', gameName);

        // Navigate to game page
        window.location.href = 'game.html';
    }

    escapeHtml(text) {
        const div = document.createElement('div');
        div.textContent = text;
        return div.innerHTML;
    }
}

// Initialize lobby manager
const lobbyManager = new LobbyManager();
