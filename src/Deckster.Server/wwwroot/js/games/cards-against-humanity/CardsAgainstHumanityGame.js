import {BlackCard} from "./BlackCard.js";
import {CardsAgainstHumanityPlayer} from "./CardsAgainstHumanityPlayer.js";
import {WhiteCard} from "./WhiteCard.js";

export class CardsAgainstHumanityGame {
  /** @type {BlackCard[]} */
  #blackPile = [];
  /** @type {WhiteCard[]} */
  #whitePile = [];
  /** @type {WhiteCard[]} */
  #whiteDiscardPile = [];

  /** @type {CardsAgainstHumanityPlayer[]} */
  #players = [];
  /** @type {BlackCard} */
  #blackCard = undefined;

  /** @type {CardsAgainstHumanityPlayer} */
  #currentCzar = undefined;

  /** @type {number} */
  #currentCzarIndex = undefined;
  
  /**
   * @param {CardsAgainstHumanityGame} o
   * @returns {CardsAgainstHumanityGame}
   */
  static parse(o) {
    const ret = new CardsAgainstHumanityGame();
    ret.blackPile = o.blackPile.map(BlackCard.parse);
    ret.whitePile = o.whitePile.map(WhiteCard.parse);
    ret.whiteDiscardPile = o.whiteDiscardPile.map(WhiteCard.parse);
    ret.players = o.players.map(CardsAgainstHumanityPlayer.parse);
    ret.currentCzar = CardsAgainstHumanityPlayer.parse(o.currentCzar);
    ret.currentCzarIndex = o.currentCzarIndex;
    ret.blackCard = BlackCard.parse(o.blackCard);
    return ret;
  }

  get blackPile() {
    return this.#blackPile;
  }

  set blackPile(value) {
    this.#blackPile = value;
  }

  get whitePile() {
    return this.#whitePile;
  }

  set whitePile(value) {
    this.#whitePile = value;
  }

  get whiteDiscardPile() {
    return this.#whiteDiscardPile;
  }

  set whiteDiscardPile(value) {
    this.#whiteDiscardPile = value;
  }

  get players() {
    return this.#players;
  }

  set players(value) {
    this.#players = value;
  }
  
  get currentCzarIndex() {
    return this.#currentCzarIndex;
  }
  
  set currentCzarIndex(value) {
    this.#currentCzarIndex = value;
  }
  
  get currentCzar() {
    return this.#currentCzar;
  }
  
  set currentCzar(value) {
    this.#currentCzar = value;
  }

  get blackCard() {
    return this.#blackCard;
  }

  set blackCard(value) {
    this.#blackCard = value;
  }

}