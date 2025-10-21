export class BlackCard {
  #id = undefined;
  #text = undefined;
  #blankCount = 1;

  static parse(o) {
    const ret = new BlackCard();
    ret.id = o.id;
    ret.text = o.text;
    return ret;
  }
  
  formatText(whiteCards) {
    const blank = "______";
    
    if (!this.text.includes(blank)) {
      return `${this.text} ${whiteCards[0].text}`;
    }
    
    const parts = this.text.split(blank);
    let result = "";
    let ii=0;
    for(const part of parts) {
      result += part;
      if (ii < whiteCards.length) {
        result += whiteCards[ii].text;
      }
      ii++;
    }
    
    return result;
  }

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

  get blankCount() {
    return this.#blankCount;
  }

  set blankCount(value) {
    this.#blankCount = value;
  }
}