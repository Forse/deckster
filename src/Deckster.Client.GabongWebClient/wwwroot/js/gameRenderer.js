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
        this.suitSelectorJustOpened = false;
    }

    initialize() {
        this.setupScene();
        this.createTable();
        this.createPiles();
        this.createButtons();
        // Remove game status display - moved to 2D UI
        // this.createGameStatusDisplay();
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

        // Remove "DRAW HERE" label - not needed
        // this.stockLabel = this.createTextLabel('DRAW HERE', 3.5, 1.2);
        // this.stockLabel.position.set(-3, 0.01, -2.5);
        // this.scene.add(this.stockLabel);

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

        // Remove "PLAY HERE" label - not needed
        // this.discardLabel = this.createTextLabel('PLAY HERE', 3.5, 1.2);
        // this.discardLabel.position.set(0, 0.01, -2.5);
        // this.scene.add(this.discardLabel);
    }

    createButtons() {
        // Gabong and Bonga buttons will be positioned relative to player avatar
        // They are created in createPlayerAreas for the current player
        this.buttons = [];
    }

    createGameStatusDisplay() {
        // Create game status text on table
        this.gameStatusLabel = this.createTextLabel('Waiting for players...', 8, 2);
        this.gameStatusLabel.position.set(0, 0.01, 4);
        this.scene.add(this.gameStatusLabel);
    }

    updateGameStatus(text) {
        // Remove old label
        if (this.gameStatusLabel) {
            this.scene.remove(this.gameStatusLabel);
        }
        // Create new label with updated text
        this.gameStatusLabel = this.createTextLabel(text, 8, 2);
        this.gameStatusLabel.position.set(0, 0.01, 4);
        this.scene.add(this.gameStatusLabel);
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

        // Text using canvas texture
        const canvas = document.createElement('canvas');
        canvas.width = 512;
        canvas.height = 256;
        const ctx = canvas.getContext('2d');

        // Clear background (transparent)
        ctx.clearRect(0, 0, canvas.width, canvas.height);

        // Draw text
        ctx.fillStyle = '#ffffff';
        ctx.font = 'bold 80px Arial';
        ctx.textAlign = 'center';
        ctx.textBaseline = 'middle';
        ctx.fillText(text, canvas.width / 2, canvas.height / 2);

        const texture = new THREE.CanvasTexture(canvas);
        const textGeometry = new THREE.PlaneGeometry(1.8, 0.9);
        const textMaterial = new THREE.MeshBasicMaterial({
            map: texture,
            transparent: true,
            side: THREE.DoubleSide
        });
        const textMesh = new THREE.Mesh(textGeometry, textMaterial);
        textMesh.rotation.x = -Math.PI / 2;
        textMesh.position.y = 0.31;
        group.add(textMesh);

        group.position.set(x, 0, z);

        return group;
    }

    createTextLabel(text, width, height) {
        // Create a bordered label with text
        const canvas = document.createElement('canvas');
        canvas.width = 512;
        canvas.height = 256;
        const ctx = canvas.getContext('2d');

        // Draw border
        ctx.strokeStyle = '#ffffff';
        ctx.lineWidth = 8;
        ctx.strokeRect(4, 4, canvas.width - 8, canvas.height - 8);

        // Draw text
        ctx.fillStyle = '#ffffff';
        ctx.font = 'bold 60px Arial';
        ctx.textAlign = 'center';
        ctx.textBaseline = 'middle';
        ctx.fillText(text, canvas.width / 2, canvas.height / 2);

        const texture = new THREE.CanvasTexture(canvas);
        const geometry = new THREE.PlaneGeometry(width, height);
        const material = new THREE.MeshBasicMaterial({
            map: texture,
            transparent: true,
            side: THREE.DoubleSide
        });
        const mesh = new THREE.Mesh(geometry, material);
        mesh.rotation.x = -Math.PI / 2;
        return mesh;
    }

    createPlayerNameLabel(name) {
        // Create a name label that always faces the camera
        const canvas = document.createElement('canvas');
        canvas.width = 512;
        canvas.height = 128;
        const ctx = canvas.getContext('2d');

        // Semi-transparent background
        ctx.fillStyle = 'rgba(0, 0, 0, 0.6)';
        ctx.fillRect(0, 0, canvas.width, canvas.height);

        // Draw text
        ctx.fillStyle = '#ffffff';
        ctx.font = 'bold 48px Arial';
        ctx.textAlign = 'center';
        ctx.textBaseline = 'middle';
        ctx.fillText(name, canvas.width / 2, canvas.height / 2);

        const texture = new THREE.CanvasTexture(canvas);
        const geometry = new THREE.PlaneGeometry(2, 0.5);
        const material = new THREE.MeshBasicMaterial({
            map: texture,
            transparent: true,
            side: THREE.DoubleSide
        });
        const sprite = new THREE.Mesh(geometry, material);
        // Note: We'll need to make this face the camera in the render loop
        return sprite;
    }

    getCardImagePath(rank, suit) {
        // Validate inputs
        if (rank === null || rank === undefined || suit === null || suit === undefined) {
            console.error('Invalid card data:', { rank, suit });
            return null;
        }

        // Map suit to folder name (handle both numeric and string suits)
        const suitNames = {
            // Numeric suits
            0: 'club',
            1: 'diamond',
            2: 'heart',
            3: 'spade',
            // String suits (from server enum serialization)
            'Clubs': 'club',
            'Diamonds': 'diamond',
            'Hearts': 'heart',
            'Spades': 'spade'
        };

        // Map rank to card name
        const rankNames = {
            1: 'A',
            11: 'J',
            12: 'Q',
            13: 'K'
        };

        const suitFolder = suitNames[suit];
        if (!suitFolder) {
            console.error('Invalid suit:', suit);
            return null;
        }

        const rankName = rankNames[rank] || rank.toString();
        const suitCapitalized = suitFolder.charAt(0).toUpperCase() + suitFolder.slice(1) + 's';

        return `assets/normal_cards/individual/${suitFolder}/card${suitCapitalized}_${rankName}.png`;
    }

    createCard(rank, suit, faceUp = true) {
        const group = new THREE.Group();

        // Card dimensions
        const cardWidth = 1.5;
        const cardHeight = 2.1;
        const cardThickness = 0.05;

        // Create card box
        const cardGeometry = new THREE.BoxGeometry(cardWidth, cardThickness, cardHeight);

        if (faceUp && rank && suit !== undefined && suit !== null) {
            // FACE UP CARD - Load PNG texture
            const texturePath = this.getCardImagePath(rank, suit);

            if (!texturePath) {
                console.error('Failed to get card image path for:', { rank, suit });
                // Fall back to creating a face-down card
                faceUp = false;
            } else {
                const textureLoader = new THREE.TextureLoader();
                const texture = textureLoader.load(texturePath);
                texture.minFilter = THREE.LinearFilter;
                texture.magFilter = THREE.LinearFilter;

                // Create materials array for the box (different material for each face)
                // BoxGeometry faces: 0=right, 1=left, 2=top, 3=bottom, 4=front, 5=back
                const materials = [
                    new THREE.MeshStandardMaterial({ color: 0xffffff, roughness: 0.3 }), // right side
                    new THREE.MeshStandardMaterial({ color: 0xffffff, roughness: 0.3 }), // left side
                    new THREE.MeshStandardMaterial({ map: texture, roughness: 0.2 }), // top (card face)
                    new THREE.MeshStandardMaterial({ color: 0xffffff, roughness: 0.3 }), // bottom
                    new THREE.MeshStandardMaterial({ color: 0xffffff, roughness: 0.3 }), // front edge
                    new THREE.MeshStandardMaterial({ color: 0xffffff, roughness: 0.3 })  // back edge
                ];

                const card = new THREE.Mesh(cardGeometry, materials);
                card.castShadow = true;
                card.receiveShadow = true;
                group.add(card);
            }
        }

        if (!faceUp || !rank || suit === undefined || suit === null) {
            // FACE DOWN CARD - Load card back PNG
            const textureLoader = new THREE.TextureLoader();
            const texture = textureLoader.load('assets/normal_cards/individual/card back/cardBackBlue.png');
            texture.minFilter = THREE.LinearFilter;
            texture.magFilter = THREE.LinearFilter;

            const materials = [
                new THREE.MeshStandardMaterial({ color: 0x0033cc, roughness: 0.3 }), // right edge
                new THREE.MeshStandardMaterial({ color: 0x0033cc, roughness: 0.3 }), // left edge
                new THREE.MeshStandardMaterial({ map: texture, roughness: 0.2 }), // top (card back)
                new THREE.MeshStandardMaterial({ map: texture, roughness: 0.2 }), // bottom (card back)
                new THREE.MeshStandardMaterial({ color: 0x0033cc, roughness: 0.3 }), // front edge
                new THREE.MeshStandardMaterial({ color: 0x0033cc, roughness: 0.3 })  // back edge
            ];

            const card = new THREE.Mesh(cardGeometry, materials);
            card.castShadow = true;
            card.receiveShadow = true;
            group.add(card);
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
        console.log('=== RENDERER updateGameState ===');
        console.log('State:', state);
        console.log('Player ID:', playerId);

        this.gameState = state;
        this.playerId = playerId;

        // Clear existing cards
        this.cards.forEach(card => this.scene.remove(card));
        this.cards = [];

        // Clear existing player areas
        this.playerAreas.forEach(area => this.scene.remove(area));
        this.playerAreas = [];

        if (!state) {
            console.log('ERROR: No state provided');
            return;
        }
        if (!state.players) {
            console.log('ERROR: No players in state');
            return;
        }
        console.log('Number of players:', state.players.length);
        console.log('Round started:', state.roundStarted);
        console.log('Round started type:', typeof state.roundStarted);
        console.log('Game state:', state.state);

        // Update game status based on state
        if (!state.roundStarted) {
            console.log('=> Round NOT started');
            const playerCount = state.players ? state.players.length : 0;
            this.updateGameStatus(`Waiting for game to start... (${playerCount} players)`);
        } else {
            console.log('=> Round IS started');
            this.updateGameStatus('Round in progress');
        }

        // Update discard pile top card (only if round started)
        if (state.roundStarted && state.topOfPile && state.topOfPile.rank) {
            if (this.discardPile) {
                this.scene.remove(this.discardPile);
            }
            this.discardPile = this.createCard(state.topOfPile.rank, state.currentSuit || state.topOfPile.suit, true);
            this.discardPile.position.set(0, 0.05, 0);
            this.scene.add(this.discardPile);
            console.log('Updated discard pile:', state.topOfPile.rank, 'of', state.currentSuit || state.topOfPile.suit);
        }

        // Create player areas around the table (always show players)
        this.createPlayerAreas(state.players, state.playersOrder);

        // Position camera behind current player's avatar
        this.positionCameraForPlayer();

        // Update our hand (only if round started)
        if (state.roundStarted && state.cards !== undefined && state.cards !== null) {
            console.log('Updating player hand with', state.cards.length, 'cards');
            this.updatePlayerHand(state.cards);
        } else {
            console.log('No cards in hand or round not started');
            // Clear hand if not in round or no cards defined
            if (this.cards && this.cards.length > 0) {
                this.cards.forEach(card => this.scene.remove(card));
                this.cards = [];
            }
        }
    }

    positionCameraForPlayer() {
        // Current player is always at relative index 0 (bottom position)
        // Camera should be behind them looking at the table center
        const radius = 10; // Same as player position radius
        const cameraDistance = 8; // Distance behind player
        const cameraHeight = 8; // Height above table

        // Player at bottom is at angle PI/2, camera should be further out
        const playerAngle = Math.PI / 2;
        const playerX = Math.cos(playerAngle) * radius;
        const playerZ = Math.sin(playerAngle) * radius;

        // Position camera behind the player
        const cameraX = Math.cos(playerAngle) * (radius + cameraDistance);
        const cameraZ = Math.sin(playerAngle) * (radius + cameraDistance);

        this.camera.position.set(cameraX, cameraHeight, cameraZ);
        this.camera.lookAt(0, 0, 0); // Look at table center

        console.log('Camera positioned at:', this.camera.position);
    }

    createPlayerAreas(players, playersOrder) {
        console.log('=== Creating player areas ===');
        console.log('Players:', players);
        console.log('Players order:', playersOrder);
        console.log('Current player ID:', this.playerId);

        const numPlayers = players.length;
        const angleStep = (Math.PI * 2) / numPlayers;
        const radius = 10;

        // If playersOrder is not provided (game not started yet), use player IDs in order
        if (!playersOrder || playersOrder.length === 0) {
            console.log('No playersOrder provided, using player IDs directly');
            playersOrder = players.map(p => p.id);
        }

        // Find the current player's index
        const currentPlayerIndex = playersOrder.findIndex(id => id === this.playerId);
        console.log('Current player index:', currentPlayerIndex);

        playersOrder.forEach((playerId, originalIndex) => {
            const player = players.find(p => p.id === playerId);
            if (!player) {
                console.log('WARNING: Player not found for ID:', playerId);
                return;
            }

            // Calculate relative index (rotate so current player is at bottom)
            const relativeIndex = (originalIndex - currentPlayerIndex + numPlayers) % numPlayers;
            const isCurrentPlayer = playerId === this.playerId;

            console.log(`Player ${player.name}: original=${originalIndex}, relative=${relativeIndex}, isCurrent=${isCurrentPlayer}`);

            // Position current player at bottom (index 0), others around the table
            const angle = relativeIndex * angleStep + Math.PI / 2; // Start at bottom
            const x = Math.cos(angle) * radius;
            const z = Math.sin(angle) * radius;

            const playerGroup = new THREE.Group();
            playerGroup.position.set(x, 0, z);
            playerGroup.rotation.y = -angle;

            // Player indicator (colored shape) - consistent for each player ID
            // Use player ID hash to determine shape/color so it's consistent across viewpoints
            const playerIdHash = player.id.split('').reduce((acc, char) => acc + char.charCodeAt(0), 0);
            const colors = [0xff6b6b, 0x4ecdc4, 0xffd93d, 0x6bcf7f];
            const shapes = ['box', 'sphere', 'cone', 'cylinder'];
            const color = colors[playerIdHash % colors.length];
            const shape = shapes[playerIdHash % shapes.length];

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

            // Add player name label above avatar - but NOT for current player
            if (!isCurrentPlayer) {
                const nameLabel = this.createPlayerNameLabel(player.name);
                nameLabel.position.set(0, 1.8, 0);
                // Rotate label to face the center (negate the player group rotation)
                nameLabel.rotation.y = angle;
                playerGroup.add(nameLabel);
            }

            // Add Gabong and Bonga buttons on either side of current player's avatar
            if (isCurrentPlayer) {
                // Calculate perpendicular positions (left and right from camera perspective)
                // Player is at angle, so perpendicular is angle ± PI/2
                const buttonDistance = 2.5; // Distance from avatar center
                const bongaButtonHeight = 0; // Height above ground
                const gabongButtonHeight = 0; // Height above ground

                // Left button (Gabong) - perpendicular to player angle, toward left from camera
                const leftAngle = angle - Math.PI ;
                const gabongButton = this.createButton('GABONG', 0xff6b6b, 0, 0);
                gabongButton.position.set(
                    Math.cos(leftAngle) * buttonDistance,
                    gabongButtonHeight,
                    Math.sin(leftAngle) * buttonDistance
                );
                // Rotate to face camera (toward center and camera)
                gabongButton.rotation.y = angle;
                gabongButton.userData = { type: 'gabongButton' };
                playerGroup.add(gabongButton);
                this.buttons.push(gabongButton);

                // Right button (Bonga) - perpendicular to player angle, toward right from camera
                const rightAngle = angle + 0 * Math.PI ;
                const bongaButton = this.createButton('BONGA', 0x4ecdc4, 0, 0);
                bongaButton.position.set(
                    Math.cos(rightAngle) * buttonDistance,
                    bongaButtonHeight,
                    Math.sin(rightAngle) * buttonDistance
                );
                // Rotate to face camera (toward center and camera)
                bongaButton.rotation.y = angle;
                bongaButton.userData = { type: 'bongaButton' };
                playerGroup.add(bongaButton);
                this.buttons.push(bongaButton);
            }

            // Check if this player is the Gabong master
            if (this.gameState && player.id === this.gameState.players.find(p => p.id === playerId)?.id) {
                // Add cowboy hat if they're the master (we'll need to track this properly)
                // For now, skip - will implement when we have proper master tracking
            }

            // Card back indicators (show number of cards) - only for other players
            if (!isCurrentPlayer) {
                const cardCount = player.numberOfCards || 0;
                const cardSpacing = 0.25;

                // Position cards between avatar and table center (inward from avatar)
                const cardsDistance = 2.5; // Distance from avatar toward center
                const cardsX = -Math.cos(angle) * cardsDistance;
                const cardsZ = -Math.sin(angle) * cardsDistance;

                // Create a small fan of card backs
                const startOffset = -(cardCount - 1) * cardSpacing / 2;

                for (let i = 0; i < Math.min(cardCount, 10); i++) {
                    const card = this.createCard(null, null, false);
                    // Position cards in a horizontal line perpendicular to the radius
                    const perpAngle = angle + Math.PI / 2;
                    const offsetX = Math.cos(perpAngle) * (startOffset + i * cardSpacing);
                    const offsetZ = Math.sin(perpAngle) * (startOffset + i * cardSpacing);

                    card.position.set(cardsX + offsetX, 0.8, cardsZ + offsetZ);
                    card.rotation.y = -angle; // Face toward center
                    card.rotation.x = -Math.PI / 8; // Tilt toward center
                    card.scale.set(0.6, 0.6, 0.6);
                    playerGroup.add(card);
                }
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

        // Player is at bottom (south) position at angle PI/2, radius 10
        const playerRadius = 10;
        const playerAngle = Math.PI / 2;

        // Hand center should be closer to avatar - just 2 units from avatar toward center
        const handDistance = 2;
        const handCenterX = Math.cos(playerAngle) * (playerRadius - handDistance);
        const handCenterZ = Math.sin(playerAngle) * (playerRadius - handDistance);

        // Lay cards flat on table in a row
        const numCards = cards.length;
        const cardScale = 0.75; // Scale cards to 75% of original size
        const cardSpacing = 1.2; // Adjusted spacing for smaller cards (75% of 1.6)
        const totalWidth = (numCards - 1) * cardSpacing;
        const startX = handCenterX - totalWidth / 2;

        cards.forEach((cardData, index) => {
            const card = this.createCard(cardData.rank, cardData.suit, true);

            // Scale card to 75%
            card.scale.set(cardScale, cardScale, cardScale);

            // Position cards in a horizontal row above the table
            const x = startX + index * cardSpacing;
            const y = 19; // Raised higher above table to avoid intersection
            const z = handCenterZ;

            card.position.set(x, y, z);

            // Lay cards flat on table, no rotation
            card.rotation.x = 0.5 * (Math.PI / 2); // Angled (face up)
            card.rotation.y = 0;
            card.rotation.z = 0;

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

            // Set flag to prevent onClick from triggering immediately after drag
            this.justFinishedDragging = true;
            setTimeout(() => {
                this.justFinishedDragging = false;
            }, 100);

            this.dragging = false;
            this.draggedCard = null;
            this.controls.enabled = true;
            document.body.style.cursor = 'default';
        }
    }

    onClick(event) {
        if (this.dragging || this.justFinishedDragging) return; // Don't handle click if we were dragging

        this.updateMousePosition(event);
        this.raycaster.setFromCamera(this.mouse, this.camera);

        // Check for suit selector button clicks (prioritize these when visible)
        if (this.suitButtons && this.suitButtons.length > 0) {
            // Ignore clicks if suit selector was just opened (prevents immediate selection)
            if (this.suitSelectorJustOpened) {
                console.log('Ignoring click - suit selector just opened');
                return;
            }

            const suitIntersects = this.raycaster.intersectObjects(this.suitButtons, true);
            if (suitIntersects.length > 0) {
                const button = suitIntersects[0].object.parent || suitIntersects[0].object;
                console.log('Suit selector clicked:', button.userData);
                if (button.userData.suit !== undefined) {
                    this.handleSuitSelection(button.userData.suit);
                }
                return;
            }
        }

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
        console.log('Card dropped:', cardData);

        // Check if card is over discard pile (liberal drop zone)
        const distance = card.position.distanceTo(this.discardPile.position);

        if (distance < 8) { // Liberal drop zone
            // Check if it's an 8 - need to select suit (use == for loose comparison)
            console.log('Card rank:', cardData.rank, 'type:', typeof cardData.rank);
            if (cardData.rank == 8) {
                console.log('This is an 8! Showing suit selector...');
                this.selectedCardFor8 = cardData;
                this.showSuitSelector();
                return;
            }

            try {
                console.log('Playing card:', cardData);
                await this.client.putCard(cardData);
            } catch (error) {
                console.error('Error playing card:', error);
            }
        }

        // Reset card position (will be updated on next state update)
        this.updateGameState(this.gameState, this.playerId);
    }

    showSuitSelector() {
        // Create suit selector as card images of 8's in different suits
        this.suitSelectorVisible = true;
        this.suitSelectorJustOpened = true;

        // Clear the flag after a short delay to allow clicks
        setTimeout(() => {
            this.suitSelectorJustOpened = false;
            console.log('Suit selector ready for clicks');
        }, 300);

        // Use string names for suits as expected by the server
        const suits = [
            { name: 'Clubs', value: 'Clubs' },
            { name: 'Diamonds', value: 'Diamonds' },
            { name: 'Hearts', value: 'Hearts' },
            { name: 'Spades', value: 'Spades' }
        ];

        this.suitButtons = [];

        // Position cards floating in the middle of the view, easily visible
        // Cards should be at mid-height and mid-distance between camera and center
        const spacing = 3; // Larger spacing for visibility
        const totalWidth = (suits.length - 1) * spacing;
        const startX = -totalWidth / 2;
        const y = 4; // Mid-height between table and camera
        const z = 8; // Mid-way between center (0) and camera (~18)

        suits.forEach((suit, index) => {
            // Create card showing 8 of the suit - createCard expects suit string
            const card = this.createCard(8, suit.value, true);
            const x = startX + index * spacing;
            card.position.set(x, y, z);

            // Face cards toward camera (stand upright)
            card.rotation.x = 0.5 * Math.PI / 2 // Tilt slightly for better view
            card.rotation.y = 0;
            card.rotation.z = 0;

            card.userData = { type: 'suitSelector', suit: suit.value };
            this.suitButtons.push(card);
            this.scene.add(card);

            console.log(`Suit card ${suit.value} positioned at (${x}, ${y}, ${z})`);
        });

        console.log('Suit selector shown with', this.suitButtons.length, 'cards');
    }

    hideSuitSelector() {
        if (this.suitButtons) {
            this.suitButtons.forEach(button => this.scene.remove(button));
            this.suitButtons = [];
        }
        this.suitSelectorVisible = false;
    }

    async handleSuitSelection(suit) {
        console.log('Suit selected:', suit, 'for card:', this.selectedCardFor8);
        if (this.selectedCardFor8) {
            try {
                await this.client.putCard(this.selectedCardFor8, suit);
                this.hideSuitSelector();
                this.selectedCardFor8 = null;
            } catch (error) {
                console.error('Error playing 8 with selected suit:', error);
            }
        }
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
            const baseY = 0.65;
            const hover = Math.sin(time * 2 + index * 0.3) * 0.05;
            card.position.y = baseY + hover;
        });

        this.renderer.render(this.scene, this.camera);
    }
}
