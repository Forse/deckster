import * as THREE from 'three';
import { OrbitControls } from 'three/addons/controls/OrbitControls.js';
import { getCardString, getCardColor, SuitSymbols, Suits, isSameCard } from './cardUtils.js';

export class GabongGameRenderer {
    constructor(client, playerName) {
        this.client = client;
        this.playerName = playerName;

        this.scene = null;
        this.camera = null;
        this.renderer = null;
        this.controls = null;

        this.table = null;
        this.cards = [];
        this.playerAreas = [];
        this.buttons = [];
        this.stockPile = null;
        this.discardPile = null;

        this.dragging = false;
        this.draggedCard = null;
        this.dragPlane = null;
        this.raycaster = new THREE.Raycaster();
        this.mouse = new THREE.Vector2();

        this.gameState = null;
        this.playerId = null;
        this.cardsDrawnThisTurn = 0;

        this.suitSelectorVisible = false;
        this.selectedCardFor8 = null;
    }

    initialize() {
        this.setupScene();
        this.createTable();
        this.createPiles();
        this.createButtons();
        this.setupLighting();
        this.setupEventListeners();
        this.animate();
    }

    setupScene() {
        const canvas = document.getElementById('game-canvas');
        const container = document.getElementById('canvas-container');

        // Scene
        this.scene = new THREE.Scene();
        this.scene.background = new THREE.Color(0x1a1a2e);
        this.scene.fog = new THREE.Fog(0x1a1a2e, 50, 100);

        // Camera
        this.camera = new THREE.PerspectiveCamera(
            60,
            container.clientWidth / container.clientHeight,
            0.1,
            1000
        );
        this.camera.position.set(0, 15, 20);
        this.camera.lookAt(0, 0, 0);

        // Renderer
        this.renderer = new THREE.WebGLRenderer({ canvas, antialias: true });
        this.renderer.setSize(container.clientWidth, container.clientHeight);
        this.renderer.setPixelRatio(window.devicePixelRatio);
        this.renderer.shadowMap.enabled = true;
        this.renderer.shadowMap.type = THREE.PCFSoftShadowMap;

        // Controls
        this.controls = new OrbitControls(this.camera, this.renderer.domElement);
        this.controls.enableDamping = true;
        this.controls.dampingFactor = 0.05;
        this.controls.minDistance = 10;
        this.controls.maxDistance = 40;
        this.controls.maxPolarAngle = Math.PI / 2.2;

        // Drag plane (invisible plane for raycasting during drag)
        const planeGeometry = new THREE.PlaneGeometry(100, 100);
        const planeMaterial = new THREE.MeshBasicMaterial({ visible: false });
        this.dragPlane = new THREE.Mesh(planeGeometry, planeMaterial);
        this.dragPlane.rotation.x = -Math.PI / 2;
        this.scene.add(this.dragPlane);

        // Handle window resize
        window.addEventListener('resize', () => this.onWindowResize());
    }

    createTable() {
        // Table (green felt)
        const tableGeometry = new THREE.CylinderGeometry(12, 12, 0.5, 32);
        const tableMaterial = new THREE.MeshStandardMaterial({
            color: 0x0e7c3d,
            roughness: 0.8,
            metalness: 0.2
        });
        this.table = new THREE.Mesh(tableGeometry, tableMaterial);
        this.table.position.y = -0.25;
        this.table.receiveShadow = true;
        this.scene.add(this.table);

        // Table edge (wood)
        const edgeGeometry = new THREE.TorusGeometry(12, 0.4, 16, 32);
        const edgeMaterial = new THREE.MeshStandardMaterial({
            color: 0x4a2511,
            roughness: 0.7,
            metalness: 0.1
        });
        const edge = new THREE.Mesh(edgeGeometry, edgeMaterial);
        edge.rotation.x = Math.PI / 2;
        edge.position.y = -0.25;
        this.scene.add(edge);
    }

    createPiles() {
        // Stock pile (face-down cards to draw from)
        const stockGeometry = new THREE.BoxGeometry(1.5, 0.1, 2.1);
        const stockMaterial = new THREE.MeshStandardMaterial({
            color: 0x3333ff,
            roughness: 0.5
        });
        this.stockPile = new THREE.Mesh(stockGeometry, stockMaterial);
        this.stockPile.position.set(-3, 0.05, 0);
        this.stockPile.castShadow = true;
        this.stockPile.userData = { type: 'stockPile' };
        this.scene.add(this.stockPile);

        // Discard pile (face-up cards)
        const discardGeometry = new THREE.BoxGeometry(1.5, 0.1, 2.1);
        const discardMaterial = new THREE.MeshStandardMaterial({
            color: 0xffffff,
            roughness: 0.3
        });
        this.discardPile = new THREE.Mesh(discardGeometry, discardMaterial);
        this.discardPile.position.set(0, 0.05, 0);
        this.discardPile.castShadow = true;
        this.scene.add(this.discardPile);
    }

    createButtons() {
        // Gabong button
        const gabongButton = this.createButton('GABONG', 0xff6b6b, 4, -3);
        gabongButton.userData = { type: 'gabongButton' };
        this.buttons.push(gabongButton);
        this.scene.add(gabongButton);

        // Bonga button
        const bongaButton = this.createButton('BONGA', 0x4ecdc4, 4, 3);
        bongaButton.userData = { type: 'bongaButton' };
        this.buttons.push(bongaButton);
        this.scene.add(bongaButton);
    }

    createButton(text, color, x, z) {
        const group = new THREE.Group();

        // Button base
        const geometry = new THREE.BoxGeometry(2, 0.3, 1);
        const material = new THREE.MeshStandardMaterial({
            color: color,
            roughness: 0.4,
            metalness: 0.3
        });
        const button = new THREE.Mesh(geometry, material);
        button.position.y = 0.15;
        button.castShadow = true;
        group.add(button);

        // Text (using a simple shape for now)
        const textGeometry = new THREE.PlaneGeometry(1.8, 0.6);
        const textMaterial = new THREE.MeshBasicMaterial({
            color: 0xffffff,
            side: THREE.DoubleSide
        });
        const textMesh = new THREE.Mesh(textGeometry, textMaterial);
        textMesh.rotation.x = -Math.PI / 2;
        textMesh.position.y = 0.31;
        group.add(textMesh);

        group.position.set(x, 0, z);

        return group;
    }

    createCard(rank, suit, faceUp = true) {
        const group = new THREE.Group();

        // Card base
        const cardGeometry = new THREE.BoxGeometry(1.5, 0.05, 2.1);
        const cardMaterial = new THREE.MeshStandardMaterial({
            color: faceUp ? 0xffffff : 0x0033cc,
            roughness: 0.3,
            metalness: 0.1
        });
        const card = new THREE.Mesh(cardGeometry, cardMaterial);
        card.castShadow = true;
        card.receiveShadow = true;
        group.add(card);

        if (faceUp && rank && suit !== undefined) {
            // Card text (rank and suit)
            const cardColor = getCardColor({ rank, suit });
            const canvas = document.createElement('canvas');
            canvas.width = 256;
            canvas.height = 356;
            const ctx = canvas.getContext('2d');

            // Background
            ctx.fillStyle = '#ffffff';
            ctx.fillRect(0, 0, 256, 356);

            // Border
            ctx.strokeStyle = '#000000';
            ctx.lineWidth = 4;
            ctx.strokeRect(0, 0, 256, 356);

            // Draw rank and suit
            ctx.fillStyle = cardColor;
            ctx.font = 'bold 80px Arial';
            ctx.textAlign = 'center';
            ctx.textBaseline = 'middle';

            const rankText = rank === 1 ? 'A' :
                           rank === 11 ? 'J' :
                           rank === 12 ? 'Q' :
                           rank === 13 ? 'K' : rank.toString();
            const suitText = SuitSymbols[suit];

            ctx.fillText(rankText, 128, 100);
            ctx.font = 'bold 100px Arial';
            ctx.fillText(suitText, 128, 220);

            const texture = new THREE.CanvasTexture(canvas);
            const textMaterial = new THREE.MeshBasicMaterial({
                map: texture,
                transparent: true
            });

            const textGeometry = new THREE.PlaneGeometry(1.5, 2.1);
            const textMesh = new THREE.Mesh(textGeometry, textMaterial);
            textMesh.rotation.x = -Math.PI / 2;
            textMesh.position.y = 0.026;
            group.add(textMesh);
        }

        group.userData = { rank, suit, faceUp };
        return group;
    }

    createCowboyHat() {
        const group = new THREE.Group();

        // Hat brim
        const brimGeometry = new THREE.CylinderGeometry(0.6, 0.7, 0.1, 32);
        const hatMaterial = new THREE.MeshStandardMaterial({
            color: 0x8b4513,
            roughness: 0.8
        });
        const brim = new THREE.Mesh(brimGeometry, hatMaterial);
        brim.position.y = 0.05;
        group.add(brim);

        // Hat crown
        const crownGeometry = new THREE.CylinderGeometry(0.4, 0.4, 0.5, 32);
        const crown = new THREE.Mesh(crownGeometry, hatMaterial);
        crown.position.y = 0.4;
        group.add(crown);

        // Hat top
        const topGeometry = new THREE.SphereGeometry(0.4, 32, 16, 0, Math.PI * 2, 0, Math.PI / 2);
        const top = new THREE.Mesh(topGeometry, hatMaterial);
        top.position.y = 0.65;
        group.add(top);

        group.scale.set(0.8, 0.8, 0.8);
        return group;
    }

    setupLighting() {
        // Ambient light
        const ambientLight = new THREE.AmbientLight(0xffffff, 0.6);
        this.scene.add(ambientLight);

        // Directional light (main light)
        const dirLight = new THREE.DirectionalLight(0xffffff, 0.8);
        dirLight.position.set(10, 20, 10);
        dirLight.castShadow = true;
        dirLight.shadow.mapSize.width = 2048;
        dirLight.shadow.mapSize.height = 2048;
        dirLight.shadow.camera.near = 0.5;
        dirLight.shadow.camera.far = 50;
        dirLight.shadow.camera.left = -20;
        dirLight.shadow.camera.right = 20;
        dirLight.shadow.camera.top = 20;
        dirLight.shadow.camera.bottom = -20;
        this.scene.add(dirLight);

        // Spot light for dramatic effect
        const spotLight = new THREE.SpotLight(0xffd700, 0.5);
        spotLight.position.set(0, 15, 0);
        spotLight.angle = Math.PI / 4;
        spotLight.penumbra = 0.3;
        spotLight.castShadow = true;
        this.scene.add(spotLight);
    }

    setupEventListeners() {
        const canvas = this.renderer.domElement;

        canvas.addEventListener('mousedown', (e) => this.onMouseDown(e));
        canvas.addEventListener('mousemove', (e) => this.onMouseMove(e));
        canvas.addEventListener('mouseup', (e) => this.onMouseUp(e));
        canvas.addEventListener('click', (e) => this.onClick(e));

        // Touch events for mobile
        canvas.addEventListener('touchstart', (e) => this.onTouchStart(e));
        canvas.addEventListener('touchmove', (e) => this.onTouchMove(e));
        canvas.addEventListener('touchend', (e) => this.onTouchEnd(e));
    }

    onWindowResize() {
        const container = document.getElementById('canvas-container');
        this.camera.aspect = container.clientWidth / container.clientHeight;
        this.camera.updateProjectionMatrix();
        this.renderer.setSize(container.clientWidth, container.clientHeight);
    }

    updateGameState(state, playerId) {
        this.gameState = state;
        this.playerId = playerId;

        // Clear existing cards
        this.cards.forEach(card => this.scene.remove(card));
        this.cards = [];

        // Clear existing player areas
        this.playerAreas.forEach(area => this.scene.remove(area));
        this.playerAreas = [];

        if (!state || !state.players) return;

        // Update discard pile top card
        if (state.topOfPile && state.topOfPile.rank) {
            this.scene.remove(this.discardPile);
            this.discardPile = this.createCard(state.topOfPile.rank, state.currentSuit || state.topOfPile.suit, true);
            this.discardPile.position.set(0, 0.05, 0);
            this.scene.add(this.discardPile);
        }

        // Create player areas around the table
        this.createPlayerAreas(state.players, state.playersOrder);

        // Update our hand
        if (state.cards) {
            this.updatePlayerHand(state.cards);
        }
    }

    createPlayerAreas(players, playersOrder) {
        const numPlayers = players.length;
        const angleStep = (Math.PI * 2) / numPlayers;
        const radius = 10;

        playersOrder.forEach((playerId, index) => {
            const player = players.find(p => p.id === playerId);
            if (!player) return;

            const angle = index * angleStep - Math.PI / 2;
            const x = Math.cos(angle) * radius;
            const z = Math.sin(angle) * radius;

            const playerGroup = new THREE.Group();
            playerGroup.position.set(x, 0, z);
            playerGroup.rotation.y = -angle;

            // Player indicator (colored shape)
            const colors = [0xff6b6b, 0x4ecdc4, 0xffd93d, 0x6bcf7f];
            const shapes = ['box', 'sphere', 'cone', 'cylinder'];
            const color = colors[index % colors.length];
            const shape = shapes[index % shapes.length];

            let geometry;
            if (shape === 'box') geometry = new THREE.BoxGeometry(0.8, 0.8, 0.8);
            else if (shape === 'sphere') geometry = new THREE.SphereGeometry(0.5, 16, 16);
            else if (shape === 'cone') geometry = new THREE.ConeGeometry(0.5, 1, 16);
            else geometry = new THREE.CylinderGeometry(0.4, 0.4, 0.8, 16);

            const material = new THREE.MeshStandardMaterial({ color, roughness: 0.5 });
            const indicator = new THREE.Mesh(geometry, material);
            indicator.position.y = 0.5;
            indicator.castShadow = true;
            playerGroup.add(indicator);

            // Check if this player is the Gabong master
            if (this.gameState && player.id === this.gameState.players.find(p => p.id === playerId)?.id) {
                // Add cowboy hat if they're the master (we'll need to track this properly)
                // For now, skip - will implement when we have proper master tracking
            }

            // Card back indicators (show number of cards)
            const cardCount = player.numberOfCards || 0;
            const cardSpacing = 0.2;
            const startX = -(cardCount - 1) * cardSpacing / 2;

            for (let i = 0; i < Math.min(cardCount, 10); i++) {
                const card = this.createCard(null, null, false);
                card.position.set(startX + i * cardSpacing, 0.5, -1);
                card.rotation.x = Math.PI / 6;
                card.scale.set(0.5, 0.5, 0.5);
                playerGroup.add(card);
            }

            playerGroup.userData = { playerId: player.id, playerName: player.name };
            this.playerAreas.push(playerGroup);
            this.scene.add(playerGroup);
        });
    }

    updatePlayerHand(cards) {
        // Remove old hand cards
        this.cards.filter(c => c.userData.inHand).forEach(card => {
            this.scene.remove(card);
        });
        this.cards = this.cards.filter(c => !c.userData.inHand);

        if (!cards || cards.length === 0) return;

        // Create fan of cards in front of camera
        const cardSpacing = 1.8;
        const fanRadius = 15;
        const startAngle = -Math.PI / 6;
        const endAngle = Math.PI / 6;
        const angleStep = (endAngle - startAngle) / Math.max(cards.length - 1, 1);

        cards.forEach((cardData, index) => {
            const card = this.createCard(cardData.rank, cardData.suit, true);

            const angle = startAngle + index * angleStep;
            const x = Math.sin(angle) * fanRadius;
            const y = 0.5;
            const z = 15 - Math.cos(angle) * fanRadius;

            card.position.set(x, y, z);
            card.rotation.y = -angle;
            card.rotation.x = -Math.PI / 8;

            card.userData.inHand = true;
            card.userData.cardData = cardData;
            card.userData.draggable = true;

            this.cards.push(card);
            this.scene.add(card);
        });
    }

    // Input handling methods continue in next part due to length...

    onMouseDown(event) {
        this.updateMousePosition(event);

        this.raycaster.setFromCamera(this.mouse, this.camera);
        const intersects = this.raycaster.intersectObjects(this.cards, true);

        if (intersects.length > 0) {
            const card = intersects[0].object.parent;
            if (card.userData.draggable) {
                this.controls.enabled = false;
                this.dragging = true;
                this.draggedCard = card;
                document.body.style.cursor = 'grabbing';
            }
        }
    }

    onMouseMove(event) {
        this.updateMousePosition(event);

        if (this.dragging && this.draggedCard) {
            this.raycaster.setFromCamera(this.mouse, this.camera);
            const intersects = this.raycaster.intersectObject(this.dragPlane);

            if (intersects.length > 0) {
                const point = intersects[0].point;
                this.draggedCard.position.x = point.x;
                this.draggedCard.position.z = point.z;
                this.draggedCard.position.y = 2; // Lift card while dragging
            }
        }
    }

    onMouseUp(event) {
        if (this.dragging && this.draggedCard) {
            this.handleCardDrop(this.draggedCard);
            this.dragging = false;
            this.draggedCard = null;
            this.controls.enabled = true;
            document.body.style.cursor = 'default';
        }
    }

    onClick(event) {
        if (this.dragging) return; // Don't handle click if we were dragging

        this.updateMousePosition(event);
        this.raycaster.setFromCamera(this.mouse, this.camera);

        // Check for button clicks
        const buttonIntersects = this.raycaster.intersectObjects(this.buttons, true);
        if (buttonIntersects.length > 0) {
            const button = buttonIntersects[0].object.parent;
            this.handleButtonClick(button.userData.type);
            return;
        }

        // Check for stock pile click
        const stockIntersects = this.raycaster.intersectObject(this.stockPile);
        if (stockIntersects.length > 0) {
            this.handleDrawCard();
            return;
        }
    }

    onTouchStart(event) {
        if (event.touches.length === 1) {
            event.preventDefault();
            this.onMouseDown({ clientX: event.touches[0].clientX, clientY: event.touches[0].clientY });
        }
    }

    onTouchMove(event) {
        if (event.touches.length === 1) {
            event.preventDefault();
            this.onMouseMove({ clientX: event.touches[0].clientX, clientY: event.touches[0].clientY });
        }
    }

    onTouchEnd(event) {
        event.preventDefault();
        this.onMouseUp({});
    }

    updateMousePosition(event) {
        const rect = this.renderer.domElement.getBoundingClientRect();
        this.mouse.x = ((event.clientX - rect.left) / rect.width) * 2 - 1;
        this.mouse.y = -((event.clientY - rect.top) / rect.height) * 2 + 1;
    }

    async handleCardDrop(card) {
        const cardData = card.userData.cardData;

        // Check if card is over discard pile (liberal drop zone)
        const distance = card.position.distanceTo(this.discardPile.position);

        if (distance < 8) { // Liberal drop zone
            // Check if it's an 8 - need to select suit
            if (cardData.rank === 8) {
                this.selectedCardFor8 = cardData;
                this.showSuitSelector();
                return;
            }

            try {
                await this.client.putCard(cardData);
            } catch (error) {
                console.error('Error playing card:', error);
            }
        }

        // Reset card position (will be updated on next state update)
        this.updateGameState(this.gameState, this.playerId);
    }

    showSuitSelector() {
        // Create suit selector buttons in the scene
        this.suitSelectorVisible = true;

        const suits = [
            { name: 'Clubs', value: Suits.CLUBS, color: 0x000000, symbol: '♣' },
            { name: 'Diamonds', value: Suits.DIAMONDS, color: 0xff0000, symbol: '♦' },
            { name: 'Hearts', value: Suits.HEARTS, color: 0xff0000, symbol: '♥' },
            { name: 'Spades', value: Suits.SPADES, color: 0x000000, symbol: '♠' }
        ];

        this.suitButtons = [];

        suits.forEach((suit, index) => {
            const button = this.createButton(suit.symbol, 0xffffff, -3 + index * 2, -6);
            button.userData = { type: 'suitSelector', suit: suit.value };
            this.suitButtons.push(button);
            this.scene.add(button);
        });
    }

    hideSuitSelector() {
        if (this.suitButtons) {
            this.suitButtons.forEach(button => this.scene.remove(button));
            this.suitButtons = [];
        }
        this.suitSelectorVisible = false;
    }

    async handleButtonClick(buttonType) {
        if (buttonType === 'gabongButton') {
            try {
                await this.client.playGabong();
            } catch (error) {
                console.error('Error playing Gabong:', error);
            }
        } else if (buttonType === 'bongaButton') {
            try {
                await this.client.playBonga();
            } catch (error) {
                console.error('Error playing Bonga:', error);
            }
        } else if (buttonType === 'suitSelector') {
            // This is handled by checking intersects with suitButtons
            const suit = event.target.userData?.suit;
            if (suit !== undefined && this.selectedCardFor8) {
                try {
                    await this.client.putCard(this.selectedCardFor8, suit);
                    this.hideSuitSelector();
                    this.selectedCardFor8 = null;
                } catch (error) {
                    console.error('Error playing 8:', error);
                }
            }
        }
    }

    async handleDrawCard() {
        try {
            await this.client.drawCard();
            this.cardsDrawnThisTurn++;
        } catch (error) {
            console.error('Error drawing card:', error);
        }
    }

    animateCardPlayed(playerId, card) {
        // Animate card from player area to discard pile
        // For now, just update on next state refresh
        console.log(`Player ${playerId} played card:`, card);
    }

    animateCardDrawn(playerId, isPenalty = false) {
        // Animate card from stock pile to player area
        console.log(`Player ${playerId} drew ${isPenalty ? 'penalty ' : ''}card`);
    }

    animate() {
        requestAnimationFrame(() => this.animate());

        if (this.controls) {
            this.controls.update();
        }

        // Animate cards slightly
        this.cards.forEach((card, index) => {
            if (!card.userData.inHand) return;

            const time = Date.now() * 0.001;
            const baseY = 0.5;
            const hover = Math.sin(time * 2 + index * 0.3) * 0.05;
            card.position.y = baseY + hover;
        });

        this.renderer.render(this.scene, this.camera);
    }
}
