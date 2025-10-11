import { Suit } from '@generated/hearts/types';

export interface CardFrame {
    x: number;
    y: number;
    w: number;
    h: number;
}

export interface CardAtlas {
    image: string;
    size: {
        w: number;
        h: number;
    };
    format: string;
    frames: {
        [key: string]: CardFrame;
    };
}

export class CardAtlasLoader {
    private static atlas: CardAtlas | null = null;

    public static async load(): Promise<CardAtlas> {
        if (this.atlas) {
            return this.atlas;
        }

        const response = await fetch('/card_atlas.json');
        this.atlas = await response.json();
        return this.atlas!;
    }

    public static getCardKey(rank: number, suit: Suit | string): string {
        // Convert suit to lowercase string
        let suitName: string;

        // Handle both numeric enum values and string values from server
        if (typeof suit === 'string') {
            suitName = suit.toLowerCase();
        } else {
            // Numeric enum: 0=Clubs, 1=Diamonds, 2=Hearts, 3=Spades
            switch (suit) {
                case Suit.Clubs: suitName = 'clubs'; break;
                case Suit.Diamonds: suitName = 'diamonds'; break;
                case Suit.Hearts: suitName = 'hearts'; break;
                case Suit.Spades: suitName = 'spades'; break;
                default:
                    console.error(`Unknown suit enum value: ${suit}`);
                    suitName = 'hearts';
                    break;
            }
        }

        // Convert rank to string (1=A, 11=J, 12=Q, 13=K)
        let rankStr: string;
        switch (rank) {
            case 1: rankStr = 'A'; break;
            case 11: rankStr = 'J'; break;
            case 12: rankStr = 'Q'; break;
            case 13: rankStr = 'K'; break;
            default: rankStr = rank.toString(); break;
        }

        return `${suitName}_${rankStr}`;
    }

    public static getCardFrame(rank: number, suit: Suit | string): CardFrame | null {
        if (!this.atlas) {
            console.error('Card atlas not loaded yet. Call CardAtlasLoader.load() first.');
            return null;
        }

        const key = this.getCardKey(rank, suit);
        const frame = this.atlas.frames[key];

        if (!frame) {
            console.error(`Card frame not found for key: ${key}, rank: ${rank}, suit: ${suit}`);
            console.error('Available keys in atlas:', Object.keys(this.atlas.frames));
        }

        return frame || null;
    }

    public static calculateUVs(rank: number, suit: Suit | string): { uMin: number; uMax: number; vMin: number; vMax: number } | null {
        const frame = this.getCardFrame(rank, suit);
        if (!frame || !this.atlas) {
            return null;
        }

        const atlasWidth = this.atlas.size.w;
        const atlasHeight = this.atlas.size.h;

        // Add small epsilon to prevent floating point precision issues at edges
        const epsilon = 0.0001;

        // Calculate UV coordinates from pixel positions with epsilon padding
        const uMin = Math.max(epsilon, frame.x / atlasWidth);
        const uMax = Math.min(1 - epsilon, (frame.x + frame.w) / atlasWidth);

        // V coordinates are inverted in Three.js (0 is bottom, 1 is top)
        const vMin = Math.max(epsilon, 1 - (frame.y + frame.h) / atlasHeight);
        const vMax = Math.min(1 - epsilon, 1 - frame.y / atlasHeight);

        return { uMin, uMax, vMin, vMax };
    }
}
