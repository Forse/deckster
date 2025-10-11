import {CardsAgainstHumanityGame} from "./CardsAgainstHumanityGame.js";
import {CardsAgainstHumanityRequest, PickFunniestCardsRequest} from "./CardsAgainstHumanityRequest.js";

export class HistoricCardsAgainstHumanityGame {

  #events = [];
  /** @type {number} */
  #lastVersion = 0;
  
  /** @type {number} */
  #version = 0;
  /** @type {CardsAgainstHumanityGame} */
  #game = undefined;

  /**
   * @param {HistoricCardsAgainstHumanityGame} o
   * @returns {HistoricCardsAgainstHumanityGame}
   */
  static parse(o) {
    const ret = new HistoricCardsAgainstHumanityGame();
    ret.events = o.events
      .map(CardsAgainstHumanityRequest.parse)
      .filter(e => e !== undefined);
    ret.lastVersion = o.lastVersion;
    ret.game = CardsAgainstHumanityGame.parse(o.game);
    ret.version = o.events.length;
    return ret;
  }
  
  get game() {
    return this.#game;
  }
  
  set game(value) {
    this.#game = value;
  }
  
  get events() {
    return this.#events;
  }
  
  set events(value) {
    this.#events = value;
  }
  
  /** @returns {string} */
  get lastEventDisplay() {
    const event = this.events[this.events.length - 1];
    
    switch(event.type) {
      case "CardsAgainstHumanity.PickFunniestCardsRequest":
        if (event.reasoning) {
          return `Czar ${this.game.currentCzar.name} picked ${event.blackCard.formatText(event.funniestCards)} because ${event.reasoning}`;  
        }
        return `Czar ${this.game.currentCzar.name} picked ${event.blackCard.formatText(event.funniestCards)}`;
      case "CardsAgainstHumanity.PlayWhiteCardsRequest":
        const player = this.game.players.find(p => p.id === event.playerId);
        return `${player.name} played ${event.whiteCards.map(c => c.text).join(", ")}`;
    }
    return "";
  }
  
  get lastVersion() {
    return this.#lastVersion;
  }
  
  set lastVersion(value) {
    this.#lastVersion = value;
  }
}