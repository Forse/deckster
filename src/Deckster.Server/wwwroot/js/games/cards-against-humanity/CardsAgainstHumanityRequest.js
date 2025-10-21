import {DecksterMessage, DecksterRequest} from "../../DecksterRequest.js";
import {WhiteCard} from "./WhiteCard.js";
import {BlackCard} from "./BlackCard.js";

export class CardsAgainstHumanityRequest {
  /**
   * @param {DecksterMessage} o
   * @return {DecksterMessage}
   * */
  static parse(o) {
    switch(o.type) {
      case "CardsAgainstHumanity.PickFunniestCardsRequest":
        return PickFunniestCardsRequest.parse(o);
      case "CardsAgainstHumanity.PlayWhiteCardsRequest":
        return PlayWhiteCardsRequest.parse(o);
      default:
        return CardsAgainstHumanityGameCreated.parse(0);
    }
  }
}

export class PlayWhiteCardsRequest extends DecksterRequest { 
  #whiteCards = [];
   
   static parse(o) {
     const ret = new PlayWhiteCardsRequest();
     ret.playerId = o.playerId;
     ret.type = o.type;
     ret.whiteCards = o.whiteCards;
     return ret;
   }
   
   get whiteCards() {
     return this.#whiteCards;
   }
   
   set whiteCards(value) {
     this.#whiteCards = value;
   }
}

export class PickFunniestCardsRequest extends DecksterRequest {
  
  /** @type {BlackCard} */
  #blackCard = undefined;
  /** @type {WhiteCard[]} */
  #funniestCards = [];
  /** @type {string | undefined} */
  #reasoning = undefined;
  
  static parse(o) {
    const ret = new PickFunniestCardsRequest();
    ret.playerId = o.playerId;
    ret.type = o.type;
    ret.blackCard = BlackCard.parse(o.blackCard);
    ret.funniestCards = o.funniestCards.map(WhiteCard.parse);
    ret.reasoning = o.reasoning;
    return ret;
  }
  
  /** @returns {WhiteCard[]} */
  get funniestCards() {
    return this.#funniestCards;
  }
  
  set funniestCards(value) {
    this.#funniestCards = value;
  }
  
  get reasoning() {
    return this.#reasoning;
  }
  
  set reasoning(value) {
    this.#reasoning = value;
  }
}

export class CardsAgainstHumanityGameCreated extends DecksterMessage { 
  static parse(o) {
    const ret = new CardsAgainstHumanityGameCreated();
    ret.type = o.type;
    return ret;
  }
}