export class CardsAgainstHumanityPlayer {
  #name = "";
  #id = undefined;
  #whiteCards = [];
  #blackCards = [];
  #playedCards = [];

  static parse(o) {
    const ret = new CardsAgainstHumanityPlayer();
    ret.id = o.id;
    ret.name = o.name;
    ret.whiteCards = o.whiteCards;
    ret.blackCards = o.blackCards;
    ret.playedCards = o.playedCards;
    return ret;
  }

  get id() {
    return this.#id;
  }

  set id(value) {
    this.#id = value;
  }

  get name() {
    return this.#name;
  }

  set name(value) {
    this.#name = value;
  }

  get whiteCards() {
    return this.#whiteCards;
  }

  set whiteCards(value) {
    this.#whiteCards = value;
  }

  get blackCards() {
    return this.#blackCards;
  }

  set blackCards(value) {
    this.#blackCards = value;
  }

  get playedCards() {
    return this.#playedCards;
  }

  set playedCards(value) {
    this.#playedCards = value;
  }
}