export class GameUI {
    private connectionPanel: HTMLElement;
    private gameInfo: HTMLElement;
    private messageDisplay: HTMLElement;
    private statusElement: HTMLElement;

    private roundNumberEl: HTMLElement;
    private playerScoreEl: HTMLElement;
    private totalScoreEl: HTMLElement;
    private passDirectionEl: HTMLElement;
    private turnStatusEl: HTMLElement;
    private connectionStatusEl: HTMLElement;

    private devLog: HTMLElement;
    private devLogContent: HTMLElement;
    private currentTrickNumber: number = 0;

    constructor() {
        this.connectionPanel = document.getElementById('connection-panel')!;
        this.gameInfo = document.getElementById('game-info')!;
        this.messageDisplay = document.getElementById('message-display')!;
        this.statusElement = document.getElementById('status')!;

        this.roundNumberEl = document.getElementById('round-number')!;
        this.playerScoreEl = document.getElementById('player-score')!;
        this.totalScoreEl = document.getElementById('total-score')!;
        this.passDirectionEl = document.getElementById('pass-direction')!;
        this.turnStatusEl = document.getElementById('turn-status')!;
        this.connectionStatusEl = document.getElementById('connection-status')!;

        this.devLog = document.getElementById('dev-log')!;
        this.devLogContent = document.getElementById('dev-log-content')!;

        // Setup clear button
        const clearButton = document.getElementById('dev-log-clear')!;
        clearButton.addEventListener('click', () => this.clearDevLog());
    }

    public showConnectionPanel(): void {
        this.connectionPanel.classList.remove('hidden');
        this.gameInfo.classList.add('hidden');
    }

    public hideConnectionPanel(): void {
        this.connectionPanel.classList.add('hidden');
        this.gameInfo.classList.remove('hidden');
    }

    public setConnectionStatus(message: string): void {
        this.connectionStatusEl.textContent = message;
    }

    public updateGameInfo(data: {
        roundNumber?: number;
        playerScore?: number;
        totalScore?: number;
        passDirection?: string;
        isMyTurn?: boolean;
    }): void {
        if (data.roundNumber !== undefined) {
            this.roundNumberEl.textContent = data.roundNumber.toString();
        }
        if (data.playerScore !== undefined) {
            this.playerScoreEl.textContent = data.playerScore.toString();
        }
        if (data.totalScore !== undefined) {
            this.totalScoreEl.textContent = data.totalScore.toString();
        }
        if (data.passDirection !== undefined) {
            this.passDirectionEl.textContent = `Pass: ${data.passDirection}`;
        }
        if (data.isMyTurn !== undefined) {
            this.turnStatusEl.textContent = data.isMyTurn ? "Your turn!" : "Waiting...";
            this.turnStatusEl.style.color = data.isMyTurn ? '#4caf50' : '#666';
        }
    }

    public setStatus(message: string): void {
        this.statusElement.textContent = message;
    }

    public showMessage(message: string, duration: number = 3000): void {
        this.messageDisplay.textContent = message;
        this.messageDisplay.classList.add('show');

        setTimeout(() => {
            this.messageDisplay.classList.remove('show');
        }, duration);
    }

    public getConnectionInputs(): {
        playerName: string;
        gameId: string;
    } {
        return {
            playerName: (document.getElementById('player-name') as HTMLInputElement).value,
            gameId: (document.getElementById('game-id') as HTMLInputElement).value,
        };
    }

    public setConnectButtonEnabled(enabled: boolean): void {
        const button = document.getElementById('connect-btn') as HTMLButtonElement;
        button.disabled = !enabled;
    }

    public showDevLog(): void {
        this.devLog.classList.remove('hidden');
    }

    public hideDevLog(): void {
        this.devLog.classList.add('hidden');
    }

    public clearDevLog(): void {
        this.devLogContent.innerHTML = '';
        this.currentTrickNumber = 0;
    }

    public logNewTrick(trickNumber: number): void {
        const entry = document.createElement('div');
        entry.className = 'log-entry log-trick-header';
        entry.textContent = `=== Trick ${trickNumber} ===`;
        this.devLogContent.appendChild(entry);
        this.currentTrickNumber = trickNumber;
        this.scrollToBottom();
    }

    public logCardPlay(playerName: string, card: string): void {
        const entry = document.createElement('div');
        entry.className = 'log-entry log-card-play';
        entry.textContent = `${playerName} played ${card}`;
        this.devLogContent.appendChild(entry);
        this.scrollToBottom();
    }

    public logTrickResult(winnerName: string, winningCard: string, points: number): void {
        const entry = document.createElement('div');
        entry.className = 'log-entry log-trick-result';
        entry.textContent = `→ Winner: ${winnerName} with ${winningCard} (+${points} pts)`;
        this.devLogContent.appendChild(entry);
        this.scrollToBottom();
    }

    public logRoundEnd(roundNumber: number): void {
        const entry = document.createElement('div');
        entry.className = 'log-entry';
        entry.style.color = '#ff00ff';
        entry.style.fontWeight = 'bold';
        entry.style.marginTop = '12px';
        entry.style.marginBottom = '12px';
        entry.textContent = `========== Round ${roundNumber} Ended ==========`;
        this.devLogContent.appendChild(entry);
        this.scrollToBottom();
    }

    private scrollToBottom(): void {
        this.devLogContent.scrollTop = this.devLogContent.scrollHeight;
    }
}
