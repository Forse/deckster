export class CardsAgainstHumanityGameElement extends HTMLElement { 
  
  #rendered = false;
  
  constructor() {
    super();
  }
  
  connectedCallback() {
    this.#render();
  }
  
  #render() {
    if (this.#rendered) {
      return;
    }
    this.#rendered = true;
    
    this.innerHTML = `
      <h1>Cards Against Humanity</h1>
      <p>This is a placeholder for the Cards Against Humanity game.</p>
    `;
  }
}

customElements.define('cards-against-humanity-game', CardsAgainstHumanityGameElement);