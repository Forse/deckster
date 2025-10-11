import {html} from "../../html.js";
import {HistoricCardsAgainstHumanityGame} from "./HistoricCardsAgainstHumanityGame.js";

export class CardsAgainstHumanityGameElement extends HTMLElement { 
  
  /** @type {boolean} */
  #rendered = false;
  /** @type {HistoricCardsAgainstHumanityGame | undefined} */
  #model = undefined;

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
    this.style.alignItems = "stretch";
    this.style.alignItems = "stretch";
    
    const current = html`<div style="display:flex; flex-direction: column;">
        <div>Move ${model.version}</div>
        <div>Czar: ${model.game.currentCzar.name}</div>
        <div>Black card: ${model.game.blackCard.text}</div>
        <div>${model.lastEventDisplay}</div>
    </div>`;
    
    this.appendChild(current);
    
    for (const player of model.game.players) {
      const container = html`<div><div>${player.name}</div><div>White cards:</div></div>`;
      const ul = html`<ul></ul>`;
      container.appendChild(ul);
      for(const whiteCard of player.whiteCards) {
        const li = html`<li>${whiteCard.text}</li>`;
        ul.appendChild(li);
      }
      this.appendChild(container);
    }

    this.#rendered = true;
  }
}

customElements.define('cards-against-humanity-game', CardsAgainstHumanityGameElement);