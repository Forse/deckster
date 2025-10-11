export class CardsAgainstHumanityGame {
  
  /**
   * @param {CardsAgainstHumanityGame} o
   * @returns {CardsAgainstHumanityGame}
   */
  static parse(o) {
    
  }
}

export class HistoricCardsAgainstHumanityGame {
  
  events = [];
  /** @type {number} */
  lastVersion = 0;
  /** @type {CardsAgainstHumanityGame} */
  game = undefined;

  /** 
   * @param {HistoricCardsAgainstHumanityGame} o
   * @returns {HistoricCardsAgainstHumanityGame}
   */
  static parse(o) {
    const ret = new HistoricCardsAgainstHumanityGame();
    ret.lastVersion = o.lastVersion;
    ret.game = CardsAgainstHumanityGame.parse(o.game);
  }
}

export class CardsAgainstHumanityGameElement extends HTMLElement { 
  
  /** @type {boolean} */
  #rendered = false;
  /** @type {HistoricCardsAgainstHumanityGame | undefined} */
  #model = undefined;
  
  static get observedAttributes() {
    return ["game"];
  }

  constructor() {
    super();
  }
  
  attributeChangedCallback(name, oldValue, newValue){
    if (oldValue === newValue) {
      return;
    }

    switch(name) {
      case "game":
        this.#model = newValue;
        this.#rendered = false;
        this.#render();
        break;
    }
  }


  connectedCallback() {
    this.#render();
  }
  
  #render() {
    const model = this.#model;
    if (this.#rendered || !this.model) {
      return;
    }
    this.#rendered = true;
    
    this.innerHTML = `
      <h1>Cards Against Humanity</h1>
      <p>To be replaced</p>
    `;
  }
}

customElements.define('cards-against-humanity-game', CardsAgainstHumanityGameElement);