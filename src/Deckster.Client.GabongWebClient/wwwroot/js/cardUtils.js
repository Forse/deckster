// Card utility functions

export const Suits = {
    CLUBS: 0,
    DIAMONDS: 1,
    HEARTS: 2,
    SPADES: 3
};

export const SuitNames = {
    0: 'Clubs',
    1: 'Diamonds',
    2: 'Hearts',
    3: 'Spades'
};

export const SuitSymbols = {
    0: '♣',
    1: '♦',
    2: '♥',
    3: '♠'
};

export const SuitColors = {
    0: '#000000', // Clubs - black
    1: '#ff0000', // Diamonds - red
    2: '#ff0000', // Hearts - red
    3: '#000000'  // Spades - black
};

export const RankNames = {
    1: 'A',
    2: '2',
    3: '3',
    4: '4',
    5: '5',
    6: '6',
    7: '7',
    8: '8',
    9: '9',
    10: '10',
    11: 'J',
    12: 'Q',
    13: 'K'
};

export function getCardString(card) {
    if (!card || card.rank === 0) return '';
    return `${RankNames[card.rank]}${SuitSymbols[card.suit]}`;
}

export function getCardColor(card) {
    return SuitColors[card.suit];
}

export function isSameCard(card1, card2) {
    return card1?.rank === card2?.rank && card1?.suit === card2?.suit;
}

export function getSuitColor(suit) {
    return suit === Suits.DIAMONDS || suit === Suits.HEARTS ? '#ff0000' : '#000000';
}
