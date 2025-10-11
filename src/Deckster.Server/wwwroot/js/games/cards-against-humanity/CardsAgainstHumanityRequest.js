import {DecksterMessage, DecksterRequest} from "../../DecksterRequest.js";
import {WhiteCard} from "./WhiteCard.js";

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
  
  /** @type {WhiteCard[]} */
  #funniestCards = [];
  
  static parse(o) {
    const ret = new PickFunniestCardsRequest();
    ret.playerId = o.playerId;
    ret.type = o.type;
    ret.funniestCards = o.funniestCards.map(WhiteCard.parse);
    return ret;
  }
  
  /** @returns {WhiteCard[]} */
  get funniestCards() {
    return this.#funniestCards;
  }
  
  set funniestCards(value) {
    this.#funniestCards = value;
  }
}

export class CardsAgainstHumanityGameCreated extends DecksterMessage { 
  static parse(o) {
    const ret = new CardsAgainstHumanityGameCreated();
    ret.type = o.type;
    return ret;
  }
}