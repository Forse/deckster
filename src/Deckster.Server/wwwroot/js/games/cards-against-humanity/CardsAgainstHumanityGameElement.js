import {html} from "../../html.js";
import {HistoricCardsAgainstHumanityGame} from "./HistoricCardsAgainstHumanityGame.js";

export class CardsAgainstHumanityGameElement extends HTMLElement { 
  
  /** @type {boolean} */
  #rendered = false;
  /** @type {HistoricCardsAgainstHumanityGame | undefined} */
  #model = undefined;
  /** @type {HTMLCanvasElement | undefined} */
  #canvas = undefined;
  /** @type {CanvasRenderingContext2D | undefined} */
  #ctx = undefined;
  /** @type {string} */
  #lastSpokenEvent = "";
  /** @type {SpeechSynthesisUtterance | undefined} */
  #currentUtterance = undefined;

  #speechEnabled = true;

  constructor() {
    super();
  }
  
  set model(value) {
    if (!value) {
      this.#model = undefined;
      return;
    }
    
    this.#model = HistoricCardsAgainstHumanityGame.parse(value);
    this.#rendered = false;
    this.#render();
  }
  
  get model() {
    return this.#model;
  }
  
  connectedCallback() {
    this.#render();
  }
  
  #render() {
    const model = this.#model;
    if (this.#rendered === true || !model) {
      return;
    }
    
    this.style.display = "flex";
    this.style.flexDirection = "column";
    this.style.alignItems = "center";
    this.style.padding = "20px";
    this.style.fontFamily = "Arial, sans-serif";
    this.style.backgroundColor = "#1a4d3a";
    this.style.minHeight = "100vh";
    
    this.replaceChildren();
    
    // Create header with game info
    const header = html`<div style="
      color: white; 
      text-align: center; 
      margin-bottom: 20px;
      background: rgba(0,0,0,0.3);
      padding: 15px;
      border-radius: 10px;
      min-width: 400px;
    ">
      <h2 style="margin: 0; font-size: 24px;">Cards Against Humanity</h2>
      <div style="margin: 10px 0; font-size: 16px;">Move ${model.version} of ${model.lastVersion}</div>
      <div style="margin: 5px 0; font-size: 14px;">Czar: ${model.game.currentCzar.name}</div>
      <div style="margin: 5px 0; font-size: 14px; font-style: italic;">${model.game.blackCard.text}</div>
      <div id="lastEvent" style="margin: 10px 0; font-size: 14px; color: #ffeb3b; font-weight: bold;">
        ${model.lastEventDisplay}
      </div>
    </div>`;
    
    
    // Create canvas for table visualization
    this.#canvas = html`<canvas width="800" height="800" style="
      border: 3px solid #8B4513;
      border-radius: 15px;
      background: #2d5a3d;
      box-shadow: 0 8px 16px rgba(0,0,0,0.3);
    "></canvas>`;
    
    this.#ctx = this.#canvas.getContext('2d');
    
    // Create navigation buttons
    const buttons = html`<div style="
      display: flex; 
      gap: 10px; 
      margin-top: 20px;
      align-items: center;
    "></div>`;
    
    const first = html`<button style="
        padding: 10px 20px;
        background: #4CAF50;
        color: white;
        border: none;
        border-radius: 5px;
        cursor: pointer;
        font-size: 16px;
      ">first</button>`;
    first.addEventListener("click", () => this.#showMove(1));
    buttons.appendChild(first);
    
    if (model.version > 1) {
      const previous = html`<button style="
        padding: 10px 20px;
        background: #4CAF50;
        color: white;
        border: none;
        border-radius: 5px;
        cursor: pointer;
        font-size: 16px;
      ">← Previous</button>`;
      previous.addEventListener("click", () => this.#previousMove());
      buttons.appendChild(previous);
    }
    
    // Add speech controls
    const speechToggle = html`<button style="
      padding: 10px 20px;
      background: #2196F3;
      color: white;
      border: none;
      border-radius: 5px;
      cursor: pointer;
      font-size: 16px;
      margin: 0 10px;
    ">🔊 Toggle Speech</button>`;
    speechToggle.addEventListener("click", () => this.#toggleSpeech());
    buttons.appendChild(speechToggle);
    
    if (model.version < model.lastVersion){
      const next = html`<button style="
        padding: 10px 20px;
        background: #4CAF50;
        color: white;
        border: none;
        border-radius: 5px;
        cursor: pointer;
        font-size: 16px;
      ">Next →</button>`;
      next.addEventListener("click", () => this.#nextMove());
      buttons.appendChild(next);
    }
    
    const last = html`<button style="
        padding: 10px 20px;
        background: #4CAF50;
        color: white;
        border: none;
        border-radius: 5px;
        cursor: pointer;
        font-size: 16px;
      ">last</button>`;
    last.addEventListener("click", () => this.#showMove(model.lastVersion));
    buttons.appendChild(last);
    
    this.appendChild(header);
    this.appendChild(this.#canvas);
    this.appendChild(buttons);
    
    // Draw the table scene
    this.#drawTableScene();
    
    // Speak the current event
    this.#speakCurrentEvent();
    
    this.#rendered = true;
  }
  
  #drawTableScene() {
    if (!this.#ctx || !this.#model) return;
    
    const ctx = this.#ctx;
    const canvas = this.#canvas;
    const model = this.#model;
    
    // Clear canvas
    ctx.clearRect(0, 0, canvas.width, canvas.height);
    
    // Draw table (oval)
    const centerX = canvas.width / 2;
    const centerY = canvas.height / 2;
    const tableWidth = 400;  // Increased from 300
    const tableHeight = 250; // Increased from 200
    
    // Table shadow
    ctx.fillStyle = 'rgba(0, 0, 0, 0.3)';
    ctx.beginPath();
    ctx.ellipse(centerX + 5, centerY + 5, tableWidth/2, tableHeight/2, 0, 0, 2 * Math.PI);
    ctx.fill();
    
    // Table surface
    ctx.fillStyle = '#8B4513';
    ctx.beginPath();
    ctx.ellipse(centerX, centerY, tableWidth/2, tableHeight/2, 0, 0, 2 * Math.PI);
    ctx.fill();
    
    // Table edge
    ctx.strokeStyle = '#654321';
    ctx.lineWidth = 4;
    ctx.stroke();
    
    // Draw black card in center
    this.#drawBlackCard(centerX, centerY - 30); // Moved down slightly for bigger table
    
    // Draw players around the table
    const players = model.game.players;
    const angleStep = (2 * Math.PI) / players.length;
    const playerRadius = 280; // Increased from 220 to move players further out
    
    players.forEach((player, index) => {
      const angle = index * angleStep - Math.PI / 2; // Start from top
      
      // Adjust x position for side players to spread them out more
      let x = centerX + Math.cos(angle) * playerRadius;
      const y = centerY + Math.sin(angle) * playerRadius;
      
      // If player is on the sides (left or right), move them further out horizontally
      const normalizedAngle = ((angle + Math.PI / 2) % (2 * Math.PI));
      if (normalizedAngle > Math.PI / 4 && normalizedAngle < 3 * Math.PI / 4) {
        // Right side - move further right
        x += 40;
      } else if (normalizedAngle > 5 * Math.PI / 4 && normalizedAngle < 7 * Math.PI / 4) {
        // Left side - move further left
        x -= 40;
      }
      
      this.#drawPlayer(player, x, y, index === model.game.currentCzarIndex);
    });
    
    // Draw submitted cards if any
    if (model.game.submittedCombinations && model.game.submittedCombinations.length > 0) {
      this.#drawSubmittedCards(centerX, centerY + 50);
    }
  }
  
  #drawBlackCard(x, y) {
    const ctx = this.#ctx;
    const cardWidth = 120;  // Increased from 80
    const cardHeight = 80;  // Increased from 50
    
    // Card shadow
    ctx.fillStyle = 'rgba(0, 0, 0, 0.5)';
    ctx.fillRect(x - cardWidth/2 + 3, y - cardHeight/2 + 3, cardWidth, cardHeight);
    
    // Card background
    ctx.fillStyle = '#1a1a1a';
    ctx.fillRect(x - cardWidth/2, y - cardHeight/2, cardWidth, cardHeight);
    
    // Card border
    ctx.strokeStyle = '#333';
    ctx.lineWidth = 3; // Increased border width
    ctx.strokeRect(x - cardWidth/2, y - cardHeight/2, cardWidth, cardHeight);
    
    // Card text
    ctx.fillStyle = 'white';
    ctx.font = 'bold 12px Arial'; // Increased font size from 10px
    ctx.textAlign = 'center';
    
    const text = this.#model.game.blackCard.text;
    const maxWidth = cardWidth - 15; // Increased padding
    const words = text.split(' ');
    let line = '';
    let lineY = y - 20; // Adjusted starting position for bigger card
    
    for (let n = 0; n < words.length && lineY < y + cardHeight/2 - 8; n++) {
      const testLine = line + words[n] + ' ';
      const metrics = ctx.measureText(testLine);
      const testWidth = metrics.width;
      
      if (testWidth > maxWidth && n > 0) {
        ctx.fillText(line, x, lineY);
        line = words[n] + ' ';
        lineY += 15; // Increased line spacing
      } else {
        line = testLine;
      }
    }
    if (line && lineY < y + cardHeight/2 - 8) {
      ctx.fillText(line, x, lineY);
    }
  }
  
  #drawPlayer(player, x, y, isCzar) {
    const ctx = this.#ctx;
    
    // Player avatar (circle)
    const avatarRadius = 25;
    
    // Avatar shadow
    ctx.fillStyle = 'rgba(0, 0, 0, 0.3)';
    ctx.beginPath();
    ctx.arc(x + 2, y + 2, avatarRadius, 0, 2 * Math.PI);
    ctx.fill();
    
    // Avatar background
    ctx.fillStyle = isCzar ? '#FFD700' : '#4CAF50';
    ctx.beginPath();
    ctx.arc(x, y, avatarRadius, 0, 2 * Math.PI);
    ctx.fill();
    
    // Avatar border
    ctx.strokeStyle = isCzar ? '#FFA000' : '#388E3C';
    ctx.lineWidth = 3;
    ctx.stroke();
    
    // Player emoji/initial
    ctx.fillStyle = isCzar ? '#8B4513' : 'white';
    ctx.font = 'bold 20px Arial';
    ctx.textAlign = 'center';
    ctx.fillText(isCzar ? '👑' : player.name.charAt(0).toUpperCase(), x, y + 7);
    
    // Player name
    ctx.fillStyle = 'white';
    ctx.font = 'bold 14px Arial';
    ctx.fillText(player.name, x, y + avatarRadius + 18);
    
    // Score
    ctx.font = '12px Arial';
    ctx.fillText(`Score: ${player.score || 0}`, x, y + avatarRadius + 32);
    
    // White cards indicator
    if (player.whiteCards && player.whiteCards.length > 0) {
      const cardCount = player.whiteCards.length;
      const cardWidth = 8;
      const cardHeight = 12;
      const startX = x - (cardCount * 5) / 2;
      
      for (let i = 0; i < cardCount; i++) {
        const cardX = startX + i * 5;
        const cardY = y - avatarRadius - 20;
        
        // Card background
        ctx.fillStyle = 'white';
        ctx.fillRect(cardX, cardY, cardWidth, cardHeight);
        
        // Card border
        ctx.strokeStyle = '#ccc';
        ctx.lineWidth = 1;
        ctx.strokeRect(cardX, cardY, cardWidth, cardHeight);
      }
    }
    
    // Play status indicator
    if (player.hasPlayedThisRound) {
      ctx.fillStyle = '#4CAF50';
      ctx.beginPath();
      ctx.arc(x + avatarRadius - 5, y - avatarRadius + 5, 8, 0, 2 * Math.PI);
      ctx.fill();
      
      ctx.fillStyle = 'white';
      ctx.font = 'bold 12px Arial';
      ctx.fillText('✓', x + avatarRadius - 5, y - avatarRadius + 9);
    }
  }
  
  #drawSubmittedCards(centerX, centerY) {
    const ctx = this.#ctx;
    const combinations = this.#model.game.submittedCombinations;
    
    if (!combinations || combinations.length === 0) return;
    
    const cardWidth = 60;
    const cardHeight = 35;
    const spacing = 70;
    const totalWidth = combinations.length * spacing - (spacing - cardWidth);
    const startX = centerX - totalWidth / 2;
    
    combinations.forEach((combination, index) => {
      const x = startX + index * spacing;
      const y = centerY;
      
      // Card stack shadow
      ctx.fillStyle = 'rgba(0, 0, 0, 0.3)';
      ctx.fillRect(x + 2, y + 2, cardWidth, cardHeight);
      
      // Card background
      ctx.fillStyle = 'white';
      ctx.fillRect(x, y, cardWidth, cardHeight);
      
      // Card border
      ctx.strokeStyle = '#ddd';
      ctx.lineWidth = 1;
      ctx.strokeRect(x, y, cardWidth, cardHeight);
      
      // Card number
      ctx.fillStyle = '#333';
      ctx.font = 'bold 12px Arial';
      ctx.textAlign = 'center';
      ctx.fillText(`#${index + 1}`, x + cardWidth/2, y + cardHeight/2 + 4);
      
      // Show if this is the winning combination
      if (this.#isWinningCombination(combination)) {
        ctx.strokeStyle = '#FFD700';
        ctx.lineWidth = 3;
        ctx.strokeRect(x - 2, y - 2, cardWidth + 4, cardHeight + 4);
        
        // Winner crown
        ctx.fillStyle = '#FFD700';
        ctx.font = '16px Arial';
        ctx.fillText('👑', x + cardWidth/2, y - 10);
      }
    });
  }
  
  #isWinningCombination(combination) {
    const winner = this.#model.game.currentRoundWinner;
    if (!winner || !winner.playedCards) return false;
    
    return combination.length === winner.playedCards.length && 
           combination.every((card, index) => card.text === winner.playedCards[index]?.text);
  }
  
  #speakCurrentEvent() {
    if (this.#speechEnabled === false || !('speechSynthesis' in window)) {
      console.log('Speech synthesis not supported');
      return;
    }
    
    const eventText = this.#model.lastEventDisplay;
    
    // Don't repeat the same event
    if (eventText === this.#lastSpokenEvent || !eventText.trim()) {
      return;
    }
    
    // Cancel any ongoing speech
    if (this.#currentUtterance) {
      speechSynthesis.cancel();
    }
    
    this.#lastSpokenEvent = eventText;
    this.#currentUtterance = new SpeechSynthesisUtterance(eventText);
    
    // Configure voice settings
    this.#currentUtterance.rate = 0.8;
    this.#currentUtterance.pitch = 1.0;
    this.#currentUtterance.volume = 0.8;
    
    // Use a more natural voice if available
    const voices = speechSynthesis.getVoices();
    
    const preferredVoice = voices.find(voice => 
      voice.lang.startsWith('en') && 
      (voice.name.includes('Natural') || voice.name.includes('Enhanced'))
    ) || voices.find(voice => voice.lang.startsWith('en'));
    
    if (preferredVoice) {
      this.#currentUtterance.voice = preferredVoice;
    }
    
    speechSynthesis.speak(this.#currentUtterance);
  }
  
  #toggleSpeech() {
    const speechEnabled = !this.#speechEnabled;
    if (speechEnabled) {
      this.#speakCurrentEvent();
    }
    else {
      if (speechSynthesis.speaking) {
        speechSynthesis.cancel();
        this.#lastSpokenEvent = ""; // Reset so it can be spoken again
      }
    }
    this.#speechEnabled = speechEnabled;
  }
  
  async #nextMove() {
    const model = this.#model;
    if (!model || model.version >= model.lastVersion){
      return;
    }
    await this.#showMove(model.version + 1);
  }
  
  async #previousMove() {
    const model = this.#model;
    if (!model || model.version <= 1){
      return;
    }
    await this.#showMove(model.version - 1);
  }
  
  /** @param {number} version */
  async #showMove(version) {
    const model = this.#model;
    if (!model || version < 1 || version > model.lastVersion){
      return;
    }
    
    // Reset rendered state to trigger re-render
    this.#rendered = false;
    this.#lastSpokenEvent = ""; // Reset speech tracking
    
    const path = `${document.location.pathname}?version=${version}`;
    const response = await fetch(path, {
      method: "GET",
      headers: {
        "Accept": "application/json",
      }
    });
    if (response.ok) {
      this.model = await response.json();
    } else {
      alert("Failed to load version " + version);
    }
  }
}

customElements.define('cards-against-humanity-game', CardsAgainstHumanityGameElement);