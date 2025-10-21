export class DecksterMessage {
  /** @type {string} */
  #type = undefined;

  get type() {
    return this.#type;
  }

  set type(value) {
    this.#type = value;
  }
}

export class DecksterRequest extends DecksterMessage { 
  
  /** @type {string} */
  #playerId = undefined;
  
  get playerId() {
    return this.#playerId;
  }
  
  set playerId(value) {
    this.#playerId = value;
  }
}