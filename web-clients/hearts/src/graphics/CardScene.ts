import * as THREE from 'three';
import { Card3D } from './Card3D';
import { Card } from '@generated/hearts/types';

export class CardScene {
    private scene: THREE.Scene;
    private camera: THREE.PerspectiveCamera;
    private renderer: THREE.WebGLRenderer;
    private raycaster: THREE.Raycaster;
    private mouse: THREE.Vector2;

    public playerCards: Card3D[] = [];
    public currentTrickCards: Card3D[] = [];
    private hoveredCard: Card3D | null = null;
    private selectedCards: Card3D[] = [];
    private opponentCards: { [playerId: string]: THREE.Group } = {};
    private opponentAvatars: { [playerId: string]: THREE.Mesh } = {};
    private opponentNameLabels: { [playerId: string]: THREE.Sprite } = {};
    private static bgTexture: THREE.Texture | null = null;
    private static textureLoader = new THREE.TextureLoader();
    public isAnimatingTrick: boolean = false;
    private isAnimatingCardPlay: boolean = false;

    public onCardClick?: (card: Card3D) => void;

    constructor(container: HTMLElement) {
        // Initialize scene
        this.scene = new THREE.Scene();
        this.scene.background = new THREE.Color(0x222222);

        // Initialize camera with better angle for card game
        this.camera = new THREE.PerspectiveCamera(
            60,
            window.innerWidth / window.innerHeight,
            0.1,
            1000
        );
        // Position camera for good table overview
        this.camera.position.set(0, 10, 14);
        this.camera.lookAt(0, 0, 0);

        // Initialize renderer
        this.renderer = new THREE.WebGLRenderer({ antialias: true });
        this.renderer.setSize(window.innerWidth, window.innerHeight);
        this.renderer.shadowMap.enabled = true;
        container.appendChild(this.renderer.domElement);

        // Initialize raycaster for mouse interaction
        this.raycaster = new THREE.Raycaster();
        this.mouse = new THREE.Vector2();

        // Add lights
        this.setupLights();

        // Add table
        this.createTable();

        // Event listeners
        window.addEventListener('resize', this.onWindowResize.bind(this));
        this.renderer.domElement.addEventListener('mousemove', this.onMouseMove.bind(this));
        this.renderer.domElement.addEventListener('click', this.onClick.bind(this));

        // Start animation loop
        this.animate();
    }

    private createMonkeyTexture(): THREE.CanvasTexture {
        // Create a canvas to draw the monkey emoji
        const canvas = document.createElement('canvas');
        canvas.width = 256;
        canvas.height = 256;
        const ctx = canvas.getContext('2d');

        if (ctx) {
            // Fill background with semi-transparent brown circle
            ctx.fillStyle = '#8B4513';
            ctx.beginPath();
            ctx.arc(128, 128, 120, 0, Math.PI * 2);
            ctx.fill();

            // Add border
            ctx.strokeStyle = '#654321';
            ctx.lineWidth = 4;
            ctx.stroke();

            // Draw monkey emoji
            ctx.font = '180px Arial';
            ctx.textAlign = 'center';
            ctx.textBaseline = 'middle';
            ctx.fillText('🐵', 128, 128);
        }

        const texture = new THREE.CanvasTexture(canvas);
        texture.needsUpdate = true;
        return texture;
    }

    private createNameLabelSprite(name: string): THREE.Sprite {
        // Create a canvas to draw the text
        const canvas = document.createElement('canvas');
        const ctx = canvas.getContext('2d');

        if (!ctx) {
            // Fallback if context can't be created
            const texture = new THREE.CanvasTexture(canvas);
            const spriteMaterial = new THREE.SpriteMaterial({ map: texture });
            return new THREE.Sprite(spriteMaterial);
        }

        // Set font to measure text
        ctx.font = 'bold 48px Arial';
        const textMetrics = ctx.measureText(name);
        const textWidth = textMetrics.width;

        // Set canvas size with padding
        const padding = 20;
        canvas.width = textWidth + padding * 2;
        canvas.height = 80;

        // Need to set font again after resizing canvas
        ctx.font = 'bold 48px Arial';
        ctx.textAlign = 'center';
        ctx.textBaseline = 'middle';

        // Draw background with rounded rectangle
        ctx.fillStyle = 'rgba(0, 0, 0, 0.7)';
        this.roundRect(ctx, 0, 0, canvas.width, canvas.height, 15);
        ctx.fill();

        // Draw white border
        ctx.strokeStyle = 'rgba(255, 255, 255, 0.8)';
        ctx.lineWidth = 3;
        this.roundRect(ctx, 0, 0, canvas.width, canvas.height, 15);
        ctx.stroke();

        // Draw text
        ctx.fillStyle = '#FFFFFF';
        ctx.fillText(name, canvas.width / 2, canvas.height / 2);

        // Create sprite
        const texture = new THREE.CanvasTexture(canvas);
        texture.needsUpdate = true;
        const spriteMaterial = new THREE.SpriteMaterial({
            map: texture,
            transparent: true,
            depthTest: false, // Always render on top
        });
        const sprite = new THREE.Sprite(spriteMaterial);

        // Scale sprite to appropriate size (width based on text, height fixed)
        const scale = 1.0; // Reduced from 2.5 to 1.0
        sprite.scale.set(
            (canvas.width / canvas.height) * scale,
            scale,
            1
        );

        return sprite;
    }

    private roundRect(ctx: CanvasRenderingContext2D, x: number, y: number, width: number, height: number, radius: number): void {
        ctx.beginPath();
        ctx.moveTo(x + radius, y);
        ctx.lineTo(x + width - radius, y);
        ctx.quadraticCurveTo(x + width, y, x + width, y + radius);
        ctx.lineTo(x + width, y + height - radius);
        ctx.quadraticCurveTo(x + width, y + height, x + width - radius, y + height);
        ctx.lineTo(x + radius, y + height);
        ctx.quadraticCurveTo(x, y + height, x, y + height - radius);
        ctx.lineTo(x, y + radius);
        ctx.quadraticCurveTo(x, y, x + radius, y);
        ctx.closePath();
    }

    private setupLights(): void {
        // Ambient light
        const ambientLight = new THREE.AmbientLight(0xffffff, 0.6);
        this.scene.add(ambientLight);

        // Directional light (main light)
        const directionalLight = new THREE.DirectionalLight(0xffffff, 0.8);
        directionalLight.position.set(5, 10, 5);
        directionalLight.castShadow = true;
        this.scene.add(directionalLight);

        // Hemisphere light for better ambient
        const hemiLight = new THREE.HemisphereLight(0xffffff, 0x444444, 0.4);
        this.scene.add(hemiLight);
    }

    private createTable(): void {
        // Load table texture (stretched, not repeated)
        const tableTexture = CardScene.textureLoader.load('/bg_table.png');
        tableTexture.wrapS = THREE.ClampToEdgeWrapping;
        tableTexture.wrapT = THREE.ClampToEdgeWrapping;

        // Create table surface with texture (increased segments for smoother edges)
        const tableGeometry = new THREE.CylinderGeometry(8, 8, 0.2, 128); // Increased from 32 to 128
        const tableMaterial = new THREE.MeshStandardMaterial({
            map: tableTexture,
            roughness: 0.8,
            metalness: 0.1,
        });
        const table = new THREE.Mesh(tableGeometry, tableMaterial);
        table.position.y = -0.5;
        table.receiveShadow = true;
        this.scene.add(table);

        // Add table border (increased segments for smoother torus)
        const borderGeometry = new THREE.TorusGeometry(8, 0.15, 32, 128); // Increased from 16,32 to 32,128
        const borderMaterial = new THREE.MeshStandardMaterial({ color: 0x8b4513 });
        const border = new THREE.Mesh(borderGeometry, borderMaterial);
        border.rotation.x = Math.PI / 2;
        border.position.y = -0.4;
        this.scene.add(border);
    }

    public async addPlayerCards(cards: Card[]): Promise<void> {
        console.log('🎴 addPlayerCards called with', cards.length, 'cards');
        console.log('  - Player cards before clear:', this.playerCards.length);

        // Clear existing cards
        this.clearPlayerCards();
        console.log('  - Player cards after clear:', this.playerCards.length);

        // Sort cards by suit first, then by rank
        const sortedCards = [...cards].sort((a, b) => {
            // Get suit order (convert string to number if needed)
            const suitOrder = (suit: any): number => {
                if (typeof suit === 'string') {
                    switch (suit) {
                        case 'Clubs': return 0;
                        case 'Diamonds': return 1;
                        case 'Hearts': return 2;
                        case 'Spades': return 3;
                        default: return 0;
                    }
                }
                return suit;
            };

            const suitA = suitOrder(a.suit);
            const suitB = suitOrder(b.suit);

            // First compare by suit
            if (suitA !== suitB) {
                return suitA - suitB;
            }

            // Then compare by rank
            return a.rank - b.rank;
        });

        // Create 3D cards laid flat on the table in a row
        const N = sortedCards.length; // number of cards
        const cardSpacing = 1.3; // horizontal spacing between cards
        const baseZ = 5; // base z position (closer to camera)
        const baseY = 0.1; // cards on table surface

        sortedCards.forEach((card, i) => {
            // Position cards in a horizontal row
            const startX = -(N - 1) * cardSpacing / 2;
            const x = startX + i * cardSpacing;

            const position = new THREE.Vector3(x, baseY, baseZ);
            const card3D = new Card3D(card, position);

            // Cards are already rotated to lay flat in the geometry
            // No rotation needed - cards should be facing up correctly
            // (The geometry rotation in Card3D handles the orientation)

            // Adjust card order for proper overlap (higher index = on top)
            card3D.mesh.renderOrder = i;

            this.playerCards.push(card3D);
            this.scene.add(card3D.mesh);
        });

        console.log('  ✅ addPlayerCards complete. Final player cards count:', this.playerCards.length);
    }

    public updateOpponentCards(playerId: string, numberOfCards: number, playerIndex: number, playerName?: string): void {
        // Remove existing cards for this opponent
        if (this.opponentCards[playerId]) {
            this.scene.remove(this.opponentCards[playerId]);
            this.opponentCards[playerId].clear();
        }

        // Remove existing avatar if it exists
        if (this.opponentAvatars[playerId]) {
            this.scene.remove(this.opponentAvatars[playerId]);
        }

        // Remove existing name label if it exists
        if (this.opponentNameLabels[playerId]) {
            this.scene.remove(this.opponentNameLabels[playerId]);
            this.opponentNameLabels[playerId].material.map?.dispose();
            this.opponentNameLabels[playerId].material.dispose();
        }

        // Create a group for this opponent's cards
        const cardGroup = new THREE.Group();
        this.opponentCards[playerId] = cardGroup;

        // Define positions for opponents (left, top, right)
        const positions = [
            { x: -7, z: 0, baseRotation: Math.PI / 2 },    // Left opponent
            { x: 0, z: -7, baseRotation: Math.PI },        // Top opponent (across)
            { x: 7, z: 0, baseRotation: -Math.PI / 2 },    // Right opponent
        ];

        // Adjust playerIndex to skip current player position (0)
        const opponentPosition = positions[playerIndex % 3];

        // Load background texture for card backs if not already loaded
        if (!CardScene.bgTexture) {
            CardScene.bgTexture = CardScene.textureLoader.load('/bg.png');
            CardScene.bgTexture.wrapS = THREE.ClampToEdgeWrapping;
            CardScene.bgTexture.wrapT = THREE.ClampToEdgeWrapping;
        }

        // Create face-down cards using correct fanning formula
        const N = numberOfCards;
        const theta = Math.PI / 4; // 45 degrees fan for opponents
        const R = 5; // Smaller radius for opponents

        for (let i = 0; i < N; i++) {
            // Create face-down card with bg texture
            const cardGeometry = new THREE.PlaneGeometry(0.9, 1.3);
            const cardMaterial = new THREE.MeshStandardMaterial({
                map: CardScene.bgTexture,
                side: THREE.DoubleSide,
            });
            const cardMesh = new THREE.Mesh(cardGeometry, cardMaterial);

            // Calculate angle using correct formula: αᵢ = -θ/2 + (i / (N - 1)) * θ
            const alpha = N > 1 ? -theta/2 + (i / (N - 1)) * theta : 0;

            // Apply fanning formula relative to opponent position
            const fanX = R * Math.sin(alpha);
            const fanZ = -R * Math.cos(alpha) + R;

            if (opponentPosition.x !== 0) {
                // Left or right opponent - rotate fan coordinates
                cardMesh.position.set(
                    opponentPosition.x + fanZ * 0.3,
                    0.5,
                    fanX
                );
                cardMesh.rotation.y = opponentPosition.baseRotation + alpha;
            } else {
                // Top opponent - fan along X axis
                cardMesh.position.set(
                    fanX,
                    0.5,
                    opponentPosition.z - fanZ * 0.3
                );
                cardMesh.rotation.y = opponentPosition.baseRotation + alpha;
            }

            // Add slight tilt and render order for overlap
            cardMesh.rotation.x = -Math.PI / 15;
            cardMesh.renderOrder = i;

            cardGroup.add(cardMesh);
        }

        this.scene.add(cardGroup);

        // Create monkey head avatar behind the cards
        const monkeyTexture = this.createMonkeyTexture();
        const avatarGeometry = new THREE.CircleGeometry(1.5, 32);
        const avatarMaterial = new THREE.MeshStandardMaterial({
            map: monkeyTexture,
            transparent: true,
            side: THREE.DoubleSide,
        });
        const avatar = new THREE.Mesh(avatarGeometry, avatarMaterial);

        // Position avatar behind the cards based on opponent position
        if (opponentPosition.x !== 0) {
            // Left or right opponent
            avatar.position.set(
                opponentPosition.x + (opponentPosition.x > 0 ? 1.5 : -1.5),
                1.5,
                0
            );
            avatar.rotation.y = opponentPosition.baseRotation;
        } else {
            // Top opponent
            avatar.position.set(
                0,
                1.5,
                opponentPosition.z + (opponentPosition.z > 0 ? 1.5 : -1.5)
            );
            avatar.rotation.y = opponentPosition.baseRotation;
        }

        this.opponentAvatars[playerId] = avatar;
        this.scene.add(avatar);

        // Create name label sprite above the avatar (if name is provided)
        if (playerName) {
            const nameLabel = this.createNameLabelSprite(playerName);

            // Position label above the avatar
            // Sprite will automatically billboard (face camera)
            if (opponentPosition.x !== 0) {
                // Left or right opponent
                nameLabel.position.set(
                    opponentPosition.x + (opponentPosition.x > 0 ? 1.5 : -1.5),
                    3.5, // Above the avatar
                    0
                );
            } else {
                // Top opponent
                nameLabel.position.set(
                    0,
                    3.5, // Above the avatar
                    opponentPosition.z + (opponentPosition.z > 0 ? 1.5 : -1.5)
                );
            }

            this.opponentNameLabels[playerId] = nameLabel;
            this.scene.add(nameLabel);
        }
    }

    public async addTrickCard(card: Card, playerIndex: number): Promise<void> {
        // Position cards in the center based on player position, laid flat on table
        const positions = [
            new THREE.Vector3(0, 0.11, 2),      // South (current player)
            new THREE.Vector3(-2, 0.11, 0),     // West
            new THREE.Vector3(0, 0.11, -2),     // North
            new THREE.Vector3(2, 0.11, 0),      // East
        ];

        const position = positions[playerIndex % 4];
        const card3D = new Card3D(card, position);

        // Cards are already rotated to lay flat in the geometry
        // No additional rotation needed - cards lay flat on table

        this.currentTrickCards.push(card3D);
        this.scene.add(card3D.mesh);
    }

    public async playCardWithAnimation(card: Card, playerIndex: number, card3D?: Card3D): Promise<void> {
        // Mark that we're animating a card play
        this.isAnimatingCardPlay = true;

        try {
            let cardToAnimate: Card3D;

            if (card3D) {
                // Use the provided Card3D object (prevents race conditions)
                cardToAnimate = card3D;
                // Remove it from playerCards if it's still there
                const cardIndex = this.playerCards.indexOf(card3D);
                if (cardIndex !== -1) {
                    this.playerCards.splice(cardIndex, 1);
                }
            } else {
                // Find the card in playerCards (fallback for backward compatibility)
                const cardIndex = this.playerCards.findIndex(c =>
                    c.card.rank === card.rank && c.card.suit === card.suit
                );

                if (cardIndex === -1) {
                    console.error('Card not found in playerCards:', card);
                    return;
                }

                // Get the card3D object
                cardToAnimate = this.playerCards[cardIndex];

                // Remove from playerCards array (but don't dispose or remove from scene yet)
                this.playerCards.splice(cardIndex, 1);
            }

            // Add to currentTrickCards IMMEDIATELY (before animation)
            // This prevents race conditions where other players' notifications
            // think it's a new trick while our animation is running
            this.currentTrickCards.push(cardToAnimate);

            // Get target position for the trick
            const trickPositions = [
                new THREE.Vector3(0, 0.11, 2),      // South (current player)
                new THREE.Vector3(-2, 0.11, 0),     // West
                new THREE.Vector3(0, 0.11, -2),     // North
                new THREE.Vector3(2, 0.11, 0),      // East
            ];
            const targetPosition = trickPositions[playerIndex % 4];

            // Animate the card to the trick position
            await cardToAnimate.animateToPosition(targetPosition, 500);

            // Rearrange remaining player cards
            this.rearrangePlayerCards();
        } finally {
            // Always clear the animation flag, even if there was an error
            this.isAnimatingCardPlay = false;
        }
    }

    public async animateTrickToWinner(winnerPosition: number, delay: number = 1000): Promise<void> {
        if (this.currentTrickCards.length === 0) return;

        // Save the cards to animate and clear the array IMMEDIATELY
        // This prevents new trick cards from being cleared with the old ones
        const cardsToAnimate = [...this.currentTrickCards];
        this.currentTrickCards = [];
        console.log(`🎬 Starting trick animation with ${cardsToAnimate.length} cards. currentTrickCards cleared.`);

        // Mark that we're animating
        this.isAnimatingTrick = true;

        try {
            // Determine target position based on winner
            let targetPosition: THREE.Vector3;

            switch (winnerPosition) {
                case 0: // South (current player)
                    targetPosition = new THREE.Vector3(0, 0.5, 6);
                    break;
                case 1: // West (left)
                    targetPosition = new THREE.Vector3(-6, 0.5, 0);
                    break;
                case 2: // North (across)
                    targetPosition = new THREE.Vector3(0, 0.5, -6);
                    break;
                case 3: // East (right)
                    targetPosition = new THREE.Vector3(6, 0.5, 0);
                    break;
                default:
                    targetPosition = new THREE.Vector3(0, 0.5, 0);
            }

            // Wait for the delay to let players see the trick
            await new Promise(resolve => setTimeout(resolve, delay));

            // Animate all saved trick cards to the winner's position
            const animations = cardsToAnimate.map((card, index) => {
                // Slightly offset each card so they stack
                const offset = new THREE.Vector3(
                    (Math.random() - 0.5) * 0.3,
                    index * 0.05,
                    (Math.random() - 0.5) * 0.3
                );
                const finalPosition = targetPosition.clone().add(offset);
                return card.animateToPosition(finalPosition, 500);
            });

            // Wait for all animations to complete
            await Promise.all(animations);

            // Wait a bit more so players can see where the cards went
            await new Promise(resolve => setTimeout(resolve, 500));

            // Dispose of the animated cards
            console.log(`🗑️ Disposing ${cardsToAnimate.length} animated trick cards`);
            cardsToAnimate.forEach(card => {
                this.scene.remove(card.mesh);
                card.dispose();
            });
        } finally {
            // Always mark animation as complete, even if there was an error
            this.isAnimatingTrick = false;
            console.log('✅ Trick animation complete');
        }
    }

    public isAnimating(): boolean {
        return this.isAnimatingTrick || this.isAnimatingCardPlay;
    }

    public clearTrick(): void {
        console.log(`🗑️ Clearing trick (${this.currentTrickCards.length} cards)`);
        this.currentTrickCards.forEach(card => {
            this.scene.remove(card.mesh);
            card.dispose();
        });
        this.currentTrickCards = [];
    }

    public clearPlayerCards(): void {
        this.playerCards.forEach(card => {
            this.scene.remove(card.mesh);
            card.dispose();
        });
        this.playerCards = [];
        this.selectedCards = [];
    }

    public clearOpponentCards(): void {
        Object.keys(this.opponentCards).forEach(playerId => {
            this.scene.remove(this.opponentCards[playerId]);
            this.opponentCards[playerId].clear();
        });
        this.opponentCards = {};

        // Also clear avatars
        Object.keys(this.opponentAvatars).forEach(playerId => {
            this.scene.remove(this.opponentAvatars[playerId]);
            this.opponentAvatars[playerId].geometry.dispose();
            if (this.opponentAvatars[playerId].material instanceof THREE.Material) {
                this.opponentAvatars[playerId].material.dispose();
            }
        });
        this.opponentAvatars = {};

        // Also clear name labels
        Object.keys(this.opponentNameLabels).forEach(playerId => {
            this.scene.remove(this.opponentNameLabels[playerId]);
            this.opponentNameLabels[playerId].material.map?.dispose();
            this.opponentNameLabels[playerId].material.dispose();
        });
        this.opponentNameLabels = {};
    }

    public removePlayerCard(card: Card): void {
        const index = this.playerCards.findIndex(c =>
            c.card.rank === card.rank && c.card.suit === card.suit
        );

        if (index !== -1) {
            const card3D = this.playerCards[index];
            this.scene.remove(card3D.mesh);
            card3D.dispose();
            this.playerCards.splice(index, 1);

            // Rearrange remaining cards
            this.rearrangePlayerCards();
        }
    }

    private rearrangePlayerCards(): void {
        const N = this.playerCards.length; // number of cards
        const cardSpacing = 1.3; // horizontal spacing - same as addPlayerCards
        const baseZ = 5; // base z position - same as addPlayerCards

        this.playerCards.forEach((card, i) => {
            // Position cards in a horizontal row
            const startX = -(N - 1) * cardSpacing / 2;
            const x = startX + i * cardSpacing;

            const targetPosition = new THREE.Vector3(x, card.mesh.position.y, baseZ);

            // Animate position
            card.animateToPosition(targetPosition, 300);

            // Update render order
            setTimeout(() => {
                card.mesh.renderOrder = i;
            }, 150);
        });
    }

    public getSelectedCards(): Card3D[] {
        return this.selectedCards;
    }

    public clearSelection(): void {
        this.selectedCards.forEach(card => card.setSelected(false));
        this.selectedCards = [];
    }

    private onMouseMove(event: MouseEvent): void {
        // Calculate mouse position in normalized device coordinates
        this.mouse.x = (event.clientX / window.innerWidth) * 2 - 1;
        this.mouse.y = -(event.clientY / window.innerHeight) * 2 + 1;

        // Update raycaster
        this.raycaster.setFromCamera(this.mouse, this.camera);

        // Check for intersections with player cards
        const playerMeshes = this.playerCards.map(c => c.mesh);
        const intersects = this.raycaster.intersectObjects(playerMeshes, true);

        if (intersects.length > 0) {
            const intersectedGroup = intersects[0].object.parent;
            const card = intersectedGroup?.userData.card as Card3D;

            if (card && card !== this.hoveredCard) {
                if (this.hoveredCard) {
                    this.hoveredCard.setHovered(false);
                }
                this.hoveredCard = card;
                this.hoveredCard.setHovered(true);
            }
        } else {
            if (this.hoveredCard) {
                this.hoveredCard.setHovered(false);
                this.hoveredCard = null;
            }
        }
    }

    private onClick(event: MouseEvent): void {
        // Calculate mouse position
        this.mouse.x = (event.clientX / window.innerWidth) * 2 - 1;
        this.mouse.y = -(event.clientY / window.innerHeight) * 2 + 1;

        // Update raycaster
        this.raycaster.setFromCamera(this.mouse, this.camera);

        // Check for intersections with player cards
        const playerMeshes = this.playerCards.map(c => c.mesh);
        const intersects = this.raycaster.intersectObjects(playerMeshes, true);

        if (intersects.length > 0) {
            const intersectedGroup = intersects[0].object.parent;
            const card = intersectedGroup?.userData.card as Card3D;

            if (card) {
                this.handleCardSelection(card);
                if (this.onCardClick) {
                    this.onCardClick(card);
                }
            }
        }
    }

    private handleCardSelection(card: Card3D): void {
        const index = this.selectedCards.indexOf(card);

        if (index !== -1) {
            // Deselect
            this.selectedCards.splice(index, 1);
            card.setSelected(false);
        } else {
            // Select (limit to 3 for passing phase)
            if (this.selectedCards.length < 3) {
                this.selectedCards.push(card);
                card.setSelected(true);
            }
        }
    }

    private onWindowResize(): void {
        const width = window.innerWidth;
        const height = window.innerHeight;

        // Update camera aspect ratio
        this.camera.aspect = width / height;

        // Adjust camera position based on aspect ratio to keep scene in view
        // For narrow screens (portrait), move camera back more
        // For wide screens (landscape), keep camera closer
        const baseDistance = 14;
        const aspectRatio = width / height;

        if (aspectRatio < 1) {
            // Portrait mode - move camera back more
            this.camera.position.set(0, 10, baseDistance * (1.5 / aspectRatio));
        } else {
            // Landscape mode - normal distance
            this.camera.position.set(0, 10, baseDistance);
        }

        this.camera.lookAt(0, 0, 0);
        this.camera.updateProjectionMatrix();

        // Update renderer size
        this.renderer.setSize(width, height);
        this.renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2));
    }

    private animate(): void {
        requestAnimationFrame(this.animate.bind(this));
        this.renderer.render(this.scene, this.camera);
    }

    public dispose(): void {
        window.removeEventListener('resize', this.onWindowResize.bind(this));
        this.renderer.domElement.removeEventListener('mousemove', this.onMouseMove.bind(this));
        this.renderer.domElement.removeEventListener('click', this.onClick.bind(this));
        this.renderer.dispose();
    }
}
