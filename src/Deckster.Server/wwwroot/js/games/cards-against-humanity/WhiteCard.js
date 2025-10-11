export class WhiteCard {
  #id = undefined;
  #text = undefined;

  get id() {
    return this.#id;
  }

  set id(value) {
    this.#id = value;
  }

  get text() {
    return this.#text;
  }

  set text(value) {
    this.#text = value;
  }

  static parse(o) {
    const ret = new WhiteCard();
    ret.id = o.id;
    ret.text = o.text;
    return ret;
  }
}