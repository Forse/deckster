import * as THREE from 'three';
import { Card, Suit } from '@generated/hearts/types';

export class Card3D {
    public mesh: THREE.Group;
    public card: Card;
    private cardGeometry: THREE.ExtrudeGeometry;
    private cardMaterials: THREE.Material[];
    private isHovered = false;
    private isSelected = false;
    private static cardBackTexture: THREE.Texture | null = null;
    private static textureLoader = new THREE.TextureLoader();
    private static textureCache = new Map<string, THREE.Texture>();

    constructor(card: Card, position: THREE.Vector3) {
        this.card = card;
        this.mesh = new THREE.Group();
        this.mesh.position.copy(position);

        // Create 3D card geometry with rounded corners
        const cardWidth = 1.2;
        const cardHeight = 1.7;
        const cardThickness = 0.02; // Small thickness for 3D effect
        const cornerRadius = 0.08; // Rounded corner radius

        // Create geometry and fix UV mapping
        this.cardGeometry = this.createRoundedCardGeometry(cardWidth, cardHeight, cardThickness, cornerRadius);
        this.fixUVMapping(this.cardGeometry, cardWidth, cardHeight);

        // Load the specific card texture
        const cardTexture = this.loadCardTexture(card.rank, card.suit);

        // Load card back texture if not already loaded
        if (!Card3D.cardBackTexture) {
            Card3D.cardBackTexture = Card3D.textureLoader.load('/bg.png');
            Card3D.cardBackTexture.wrapS = THREE.ClampToEdgeWrapping;
            Card3D.cardBackTexture.wrapT = THREE.ClampToEdgeWrapping;
        }

        // Create materials for the card
        const edgeMaterial = new THREE.MeshStandardMaterial({
            color: 0xffffff, // White edges
            roughness: 0.5,
            metalness: 0.1,
        });

        const backMaterial = new THREE.MeshStandardMaterial({
            map: Card3D.cardBackTexture,
            roughness: 0.5,
            metalness: 0.1,
        });

        const frontMaterial = new THREE.MeshStandardMaterial({
            map: cardTexture,
            roughness: 0.3,
            metalness: 0.1,
        });

        // ExtrudeGeometry uses material index 0 for shape faces, 1 for bevel, 2 for extrude sides
        // We need to use an array of materials
        this.cardMaterials = [
            frontMaterial,   // Shape front face (material index 0)
            backMaterial,    // Shape back face (material index 1)
            edgeMaterial,    // Bevel/sides (material index 2)
        ];

        const cardMesh = new THREE.Mesh(this.cardGeometry, this.cardMaterials);
        // Don't rotate here - rotation will be applied when placing the card
        this.mesh.add(cardMesh);

        this.mesh.userData = { card: this };
    }

    private getSuitName(suit: Suit): string {
        console.log(`getSuitName called with suit value:`, suit, `type: ${typeof suit}`);

        // Handle both numeric enum values and string values from server
        if (typeof suit === 'string') {
            const suitStr = suit.toLowerCase();
            if (suitStr === 'clubs') return 'club';
            if (suitStr === 'diamonds') return 'diamond';
            if (suitStr === 'hearts') return 'heart';
            if (suitStr === 'spades') return 'spade';
        }

        switch (suit) {
            case Suit.Clubs: return 'club';
            case Suit.Diamonds: return 'diamond';
            case Suit.Hearts: return 'heart';
            case Suit.Spades: return 'spade';
            default:
                console.warn(`Unknown suit value: ${suit}, defaulting to heart`);
                return 'heart';
        }
    }

    private loadCardTexture(rank: number, suit: Suit): THREE.Texture {
        const suitName = this.getSuitName(suit);
        const texturePath = `/${suitName}/${rank}_${suitName}.png`;

        console.log(`Loading card texture: ${texturePath} for rank=${rank}, suit=${suit} (${typeof suit})`);

        // Check cache first
        if (Card3D.textureCache.has(texturePath)) {
            console.log(`Using cached texture: ${texturePath}`);
            return Card3D.textureCache.get(texturePath)!;
        }

        // Load and cache the texture with error handling
        const texture = Card3D.textureLoader.load(
            texturePath,
            // onLoad callback
            () => {
                console.log(`Successfully loaded texture: ${texturePath}`);
            },
            // onProgress callback
            undefined,
            // onError callback
            (error) => {
                console.error(`Failed to load texture: ${texturePath}`, error);
            }
        );
        texture.minFilter = THREE.LinearFilter;
        texture.magFilter = THREE.LinearFilter;
        texture.wrapS = THREE.ClampToEdgeWrapping;
        texture.wrapT = THREE.ClampToEdgeWrapping;
        texture.flipY = false; // Don't flip - we'll handle orientation in UV mapping
        texture.colorSpace = THREE.SRGBColorSpace;

        Card3D.textureCache.set(texturePath, texture);
        return texture;
    }

    private createRoundedCardGeometry(
        width: number,
        height: number,
        depth: number,
        radius: number
    ): THREE.ExtrudeGeometry {
        // Create a rounded rectangle shape
        // Shape will be in XY plane, extruded along Z axis
        const shape = new THREE.Shape();
        const x = -width / 2;
        const y = -height / 2;

        // Start at bottom-left corner (after radius)
        shape.moveTo(x + radius, y);

        // Bottom edge
        shape.lineTo(x + width - radius, y);

        // Bottom-right corner
        shape.quadraticCurveTo(x + width, y, x + width, y + radius);

        // Right edge
        shape.lineTo(x + width, y + height - radius);

        // Top-right corner
        shape.quadraticCurveTo(x + width, y + height, x + width - radius, y + height);

        // Top edge
        shape.lineTo(x + radius, y + height);

        // Top-left corner
        shape.quadraticCurveTo(x, y + height, x, y + height - radius);

        // Left edge
        shape.lineTo(x, y + radius);

        // Bottom-left corner (close the shape)
        shape.quadraticCurveTo(x, y, x + radius, y);

        // Extrude settings - extrude along Z to create depth
        const extrudeSettings: THREE.ExtrudeGeometryOptions = {
            depth: depth,
            bevelEnabled: true,
            bevelThickness: depth * 0.1,
            bevelSize: depth * 0.1,
            bevelSegments: 2,
        };

        const geometry = new THREE.ExtrudeGeometry(shape, extrudeSettings);

        // Don't rotate here - we'll rotate after fixing UVs
        return geometry;
    }

    private fixUVMapping(geometry: THREE.ExtrudeGeometry, width: number, height: number): void {
        const uvAttribute = geometry.attributes.uv;
        const positionAttribute = geometry.attributes.position;

        // Before rotation, ExtrudeGeometry has front face at min Z (base) and back at max Z (extruded)
        let maxZ = -Infinity;
        let minZ = Infinity;
        for (let i = 0; i < positionAttribute.count; i++) {
            const z = positionAttribute.getZ(i);
            maxZ = Math.max(maxZ, z);
            minZ = Math.min(minZ, z);
        }

        const depth = maxZ - minZ;
        const tolerance = depth * 0.4; // Larger tolerance to catch beveled edges

        console.log(`UV Mapping - maxZ: ${maxZ}, minZ: ${minZ}, depth: ${depth}, tolerance: ${tolerance}`);

        // Map both front face (minZ) and back face (maxZ) to full texture
        let frontVertexCount = 0;
        let backVertexCount = 0;

        for (let i = 0; i < positionAttribute.count; i++) {
            const x = positionAttribute.getX(i);
            const y = positionAttribute.getY(i);
            const z = positionAttribute.getZ(i);

            // Front face (base of extrusion at minZ) - this will be the top when rotated
            if (z <= minZ + tolerance) {
                // Only flip V coordinate to fix vertical orientation
                const u = (x + width / 2) / width;
                const v = 1.0 - (y + height / 2) / height;
                const clampedU = Math.max(0, Math.min(1, u));
                const clampedV = Math.max(0, Math.min(1, v));
                uvAttribute.setXY(i, clampedU, clampedV);
                frontVertexCount++;
            }
            // Back face (top of extrusion at maxZ) - this will be the bottom when rotated
            else if (z >= maxZ - tolerance) {
                // Only flip V coordinate to fix vertical orientation
                const u = (x + width / 2) / width;
                const v = 1.0 - (y + height / 2) / height;
                const clampedU = Math.max(0, Math.min(1, u));
                const clampedV = Math.max(0, Math.min(1, v));
                uvAttribute.setXY(i, clampedU, clampedV);
                backVertexCount++;
            }
        }

        console.log(`Updated UVs for ${frontVertexCount} front vertices and ${backVertexCount} back vertices`);

        uvAttribute.needsUpdate = true;

        // Now rotate the geometry so front face (minZ) faces up
        geometry.rotateX(-Math.PI / 2);
    }


    public setHovered(hovered: boolean): void {
        if (this.isHovered === hovered) return;
        this.isHovered = hovered;

        if (hovered && !this.isSelected) {
            this.mesh.position.y += 0.2; // Lift card slightly when hovered
            // Apply emissive to all materials that support it
            this.cardMaterials.forEach(mat => {
                if (mat instanceof THREE.MeshStandardMaterial) {
                    mat.emissive = new THREE.Color(0x444444);
                }
            });
        } else if (!this.isSelected) {
            this.mesh.position.y -= 0.2;
            this.cardMaterials.forEach(mat => {
                if (mat instanceof THREE.MeshStandardMaterial) {
                    mat.emissive = new THREE.Color(0x000000);
                }
            });
        }
    }

    public setSelected(selected: boolean): void {
        this.isSelected = selected;

        if (selected) {
            this.mesh.position.y = 0.4; // Lift selected card higher
            this.cardMaterials.forEach(mat => {
                if (mat instanceof THREE.MeshStandardMaterial) {
                    mat.emissive = new THREE.Color(0x888888);
                }
            });
        } else {
            this.mesh.position.y = 0.1; // Reset to table height
            this.cardMaterials.forEach(mat => {
                if (mat instanceof THREE.MeshStandardMaterial) {
                    mat.emissive = new THREE.Color(0x000000);
                }
            });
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
        this.cardMaterials.forEach(mat => mat.dispose());
    }
}
