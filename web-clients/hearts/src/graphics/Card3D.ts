import * as THREE from 'three';
import { Card, Suit } from '@generated/hearts/types';

export class Card3D {
    public mesh: THREE.Group;
    public card: Card;
    private cardGeometry: THREE.PlaneGeometry;
    private cardMaterial: THREE.MeshStandardMaterial;
    private isHovered = false;
    private isSelected = false;

    constructor(card: Card, position: THREE.Vector3) {
        this.card = card;
        this.mesh = new THREE.Group();
        this.mesh.position.copy(position);

        // Create card geometry
        this.cardGeometry = new THREE.PlaneGeometry(1.2, 1.7);

        // Create card material with color based on card
        this.cardMaterial = new THREE.MeshStandardMaterial({
            color: this.getCardColor(),
            side: THREE.DoubleSide,
        });

        const cardMesh = new THREE.Mesh(this.cardGeometry, this.cardMaterial);
        this.mesh.add(cardMesh);

        // Add card border
        const borderGeometry = new THREE.EdgesGeometry(this.cardGeometry);
        const borderMaterial = new THREE.LineBasicMaterial({ color: 0x000000, linewidth: 2 });
        const border = new THREE.LineSegments(borderGeometry, borderMaterial);
        this.mesh.add(border);

        // Add card text (simplified - would use texture in production)
        this.addCardDetails();

        this.mesh.userData = { card: this };
    }

    private getCardColor(): number {
        switch (this.card.suit) {
            case Suit.Hearts:
                return 0xff6b6b;
            case Suit.Diamonds:
                return 0xff9999;
            case Suit.Clubs:
                return 0x333333;
            case Suit.Spades:
                return 0x1a1a1a;
            default:
                return 0xffffff;
        }
    }

    private addCardDetails(): void {
        // Create a simple representation using geometry
        // In production, you'd use textures with actual card images

        // Add rank indicator (simplified)
        const rankGeometry = new THREE.CircleGeometry(0.2, 16);
        const rankMaterial = new THREE.MeshBasicMaterial({
            color: this.card.suit === Suit.Hearts || this.card.suit === Suit.Diamonds ? 0xff0000 : 0x000000
        });
        const rankMesh = new THREE.Mesh(rankGeometry, rankMaterial);
        rankMesh.position.set(-0.4, 0.6, 0.01);
        this.mesh.add(rankMesh);

        // Add suit indicator
        const suitGeometry = new THREE.CircleGeometry(0.3, this.getSuitSegments());
        const suitMaterial = new THREE.MeshBasicMaterial({
            color: this.card.suit === Suit.Hearts || this.card.suit === Suit.Diamonds ? 0xff0000 : 0x000000
        });
        const suitMesh = new THREE.Mesh(suitGeometry, suitMaterial);
        suitMesh.position.set(0, 0, 0.01);
        this.mesh.add(suitMesh);
    }

    private getSuitSegments(): number {
        // Different number of segments for visual distinction
        switch (this.card.suit) {
            case Suit.Hearts:
                return 3;
            case Suit.Diamonds:
                return 4;
            case Suit.Clubs:
                return 5;
            case Suit.Spades:
                return 6;
            default:
                return 16;
        }
    }

    public getRankString(): string {
        const ranks = ['', '', '2', '3', '4', '5', '6', '7', '8', '9', '10', 'J', 'Q', 'K', 'A'];
        return ranks[this.card.rank] || '?';
    }

    public getSuitString(): string {
        switch (this.card.suit) {
            case Suit.Hearts:
                return '♥';
            case Suit.Diamonds:
                return '♦';
            case Suit.Clubs:
                return '♣';
            case Suit.Spades:
                return '♠';
            default:
                return '?';
        }
    }

    public setHovered(hovered: boolean): void {
        if (this.isHovered === hovered) return;
        this.isHovered = hovered;

        if (hovered && !this.isSelected) {
            this.mesh.position.y += 0.3;
            this.cardMaterial.emissive = new THREE.Color(0x444444);
        } else if (!this.isSelected) {
            this.mesh.position.y -= 0.3;
            this.cardMaterial.emissive = new THREE.Color(0x000000);
        }
    }

    public setSelected(selected: boolean): void {
        this.isSelected = selected;

        if (selected) {
            this.mesh.position.y = 0.5;
            this.cardMaterial.emissive = new THREE.Color(0x888888);
        } else {
            this.mesh.position.y = 0;
            this.cardMaterial.emissive = new THREE.Color(0x000000);
        }
    }

    public animateToPosition(targetPosition: THREE.Vector3, duration: number = 500): Promise<void> {
        return new Promise((resolve) => {
            const startPosition = this.mesh.position.clone();
            const startTime = Date.now();

            const animate = () => {
                const elapsed = Date.now() - startTime;
                const progress = Math.min(elapsed / duration, 1);

                // Easing function
                const eased = progress < 0.5
                    ? 2 * progress * progress
                    : 1 - Math.pow(-2 * progress + 2, 2) / 2;

                this.mesh.position.lerpVectors(startPosition, targetPosition, eased);

                if (progress < 1) {
                    requestAnimationFrame(animate);
                } else {
                    resolve();
                }
            };

            animate();
        });
    }

    public dispose(): void {
        this.cardGeometry.dispose();
        this.cardMaterial.dispose();
    }
}
