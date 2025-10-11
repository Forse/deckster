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
    
    this.replaceChildren();
    
    const current = html`<div style="display:flex; flex-direction: column;">
        <div>Move ${model.version}</div>
        <div>Czar: ${model.game.currentCzar.name}</div>
        <div>Black card: ${model.game.blackCard.text}</div>
        <div>Last event: ${model.lastEventDisplay}</div>
    </div>`;
    
    const buttons = html`<div style="display: flex; flex-direction: row; align-items: stretch;"></div>`;
    if (model.version > 1) {
      const previous = html`<button>prev</button>`;
      previous.addEventListener("click", () => this.#previousMove());
      buttons.appendChild(previous);
    }
    
    if (model.version < model.lastVersion){
      const next = html`<button>next</button>`;
      next.addEventListener("click", () => this.#nextMove());
      buttons.appendChild(next);
    }
    
    current.appendChild(buttons);
    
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
    if (!model || model.version < 1 || model.version > model.lastVersion){
      return;
    }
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
      alert("Failed to load next version");
    }
  }
}

customElements.define('cards-against-humanity-game', CardsAgainstHumanityGameElement);