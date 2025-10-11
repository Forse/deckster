/**
 * Three.js Scene Manager for Deckster
 * Handles 3D rendering of cards and game elements
 */

import * as THREE from 'three';
import { OrbitControls } from 'three/examples/jsm/controls/OrbitControls.js';
import { EffectComposer } from 'three/examples/jsm/postprocessing/EffectComposer.js';
import { RenderPass } from 'three/examples/jsm/postprocessing/RenderPass.js';
import { ShaderPass } from 'three/examples/jsm/postprocessing/ShaderPass.js';

export class ThreeScene {
    constructor(container) {
        this.container = container;
        this.scene = null;
        this.camera = null;
        this.renderer = null;
        this.composer = null;
        this.controls = null;
        this.cards = [];
        this.dogPlayers = [];
        this.playerChipStacks = []; // Chip stacks for each player
        this.playerStackLabels = []; // Text labels for player stacks
        this.playerBets = []; // Current bet chips in front of each player
        this.playerBetLabels = []; // Labels for current bets
        this.potChips = null; // Chips in the center pot
        this.potLabel = null; // Text label for pot
        this.winnerLabel = null; // Winner announcement label
        this.playerFoldLabels = []; // "FOLDED" labels for each player
        this.animationId = null;

        this.init();
    }

    init() {
        // Create scene - LucasArts adventure game style
        this.scene = new THREE.Scene();
        this.scene.background = new THREE.Color(0x6b4e3d); // Lighter warm wood paneling

        // Create camera - slightly isometric angle for adventure game feel
        const aspect = this.container.clientWidth / this.container.clientHeight;
        this.camera = new THREE.PerspectiveCamera(60, aspect, 0.1, 1000);
        this.camera.position.set(0, 12, 16);
        this.camera.lookAt(0, 0, 0);

        // Create renderer - smooth and colorful
        this.renderer = new THREE.WebGLRenderer({ antialias: true });
        this.renderer.setSize(this.container.clientWidth, this.container.clientHeight);
        this.renderer.setPixelRatio(window.devicePixelRatio);
        this.renderer.shadowMap.enabled = true;
        this.renderer.shadowMap.type = THREE.PCFSoftShadowMap; // Soft cartoon shadows
        this.container.appendChild(this.renderer.domElement);

        // Add lights
        this.setupLights();

        // Add table
        this.createTable();

        // Add poker room elements
        this.createPokerRoom();

        // Dogs will be added dynamically based on player count
        this.dogPlayers = [];

        // Setup mouse controls
        this.setupControls();

        // Handle window resize
        window.addEventListener('resize', () => this.onWindowResize());

        // Start animation loop
        this.animate();
    }

    setupControls() {
        // Create orbit controls for mouse interaction
        this.controls = new OrbitControls(this.camera, this.renderer.domElement);

        // Configure controls
        this.controls.enableDamping = true; // Smooth camera movement
        this.controls.dampingFactor = 0.05;
        this.controls.screenSpacePanning = false;

        // Limit camera distance
        this.controls.minDistance = 12;
        this.controls.maxDistance = 35;

        // Limit vertical rotation (don't go below table)
        this.controls.maxPolarAngle = Math.PI / 2; // Don't go below horizon

        // Set target to center of table
        this.controls.target.set(0, 0, 0);

        this.controls.update();
    }

    setupPostProcessing() {
        // Create composer for post-processing
        this.composer = new EffectComposer(this.renderer);

        // Add render pass
        const renderPass = new RenderPass(this.scene, this.camera);
        this.composer.addPass(renderPass);

        // Custom pixelation shader
        const PixelShader = {
            uniforms: {
                'tDiffuse': { value: null },
                'resolution': {
                    value: new THREE.Vector2(
                        this.container.clientWidth,
                        this.container.clientHeight
                    )
                },
                'pixelSize': { value: 4.0 } // Adjust this for more/less pixelation
            },
            vertexShader: `
                varying vec2 vUv;
                void main() {
                    vUv = uv;
                    gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.0);
                }
            `,
            fragmentShader: `
                uniform sampler2D tDiffuse;
                uniform vec2 resolution;
                uniform float pixelSize;
                varying vec2 vUv;

                void main() {
                    vec2 dxy = pixelSize / resolution;
                    vec2 coord = dxy * floor(vUv / dxy);
                    gl_FragColor = texture2D(tDiffuse, coord);
                }
            `
        };

        // Add pixelation pass
        const pixelPass = new ShaderPass(PixelShader);
        pixelPass.renderToScreen = true;
        this.composer.addPass(pixelPass);
    }

    setupLights() {
        // Bright ambient light - cheerful adventure game style
        const ambientLight = new THREE.AmbientLight(0xffffff, 0.8);
        this.scene.add(ambientLight);

        // Main overhead light - bright and clear
        const overheadLight = new THREE.DirectionalLight(0xffffff, 1.0);
        overheadLight.position.set(3, 10, 5);
        overheadLight.castShadow = true;
        overheadLight.shadow.mapSize.width = 2048;
        overheadLight.shadow.mapSize.height = 2048;
        overheadLight.shadow.camera.left = -15;
        overheadLight.shadow.camera.right = 15;
        overheadLight.shadow.camera.top = 15;
        overheadLight.shadow.camera.bottom = -15;
        this.scene.add(overheadLight);

        // Secondary light from the side for fill
        const fillLight = new THREE.DirectionalLight(0xffeecc, 0.6);
        fillLight.position.set(-5, 8, 3);
        this.scene.add(fillLight);

        // Rim light for depth
        const rimLight = new THREE.DirectionalLight(0xaaccff, 0.4);
        rimLight.position.set(-3, 5, -5);
        this.scene.add(rimLight);
    }

    createTable() {
        // Poker table surface - rich, vibrant green felt
        const tableGeometry = new THREE.CylinderGeometry(8, 8, 0.4, 64);
        const tableMaterial = new THREE.MeshStandardMaterial({
            color: 0x1a7c3e, // Rich poker green
            roughness: 0.85,
            metalness: 0.05
        });
        const table = new THREE.Mesh(tableGeometry, tableMaterial);
        table.position.y = -0.2;
        table.receiveShadow = true;
        this.scene.add(table);

        // Table edge/rail - polished wood with highlight
        const edgeGeometry = new THREE.TorusGeometry(8, 0.5, 32, 64);
        const edgeMaterial = new THREE.MeshStandardMaterial({
            color: 0x8b4513, // Saddle brown
            roughness: 0.3,
            metalness: 0.2
        });
        const edge = new THREE.Mesh(edgeGeometry, edgeMaterial);
        edge.rotation.x = Math.PI / 2;
        edge.castShadow = true;
        this.scene.add(edge);

        // Add decorative inlay on rail
        const inlayGeometry = new THREE.TorusGeometry(8, 0.15, 16, 64);
        const inlayMaterial = new THREE.MeshStandardMaterial({
            color: 0xdaa520, // Goldenrod
            metalness: 0.6,
            roughness: 0.3
        });
        const inlay = new THREE.Mesh(inlayGeometry, inlayMaterial);
        inlay.rotation.x = Math.PI / 2;
        inlay.position.y = 0.3;
        this.scene.add(inlay);
    }

    createPokerRoom() {
        // Floor - rich carpet texture (adventure game style)
        const floorGeometry = new THREE.PlaneGeometry(50, 50);
        const floorMaterial = new THREE.MeshStandardMaterial({
            color: 0x8b0000, // Deep burgundy carpet
            roughness: 0.9,
            metalness: 0.0
        });
        const floor = new THREE.Mesh(floorGeometry, floorMaterial);
        floor.rotation.x = -Math.PI / 2;
        floor.position.y = -0.5;
        floor.receiveShadow = true;
        this.scene.add(floor);

        // Wood paneled walls
        const wallMaterial = new THREE.MeshStandardMaterial({
            color: 0x5c3317, // Wood color
            roughness: 0.7
        });

        // Back wall
        const backWallGeometry = new THREE.PlaneGeometry(30, 12);
        const backWall = new THREE.Mesh(backWallGeometry, wallMaterial);
        backWall.position.set(0, 5.5, -15);
        this.scene.add(backWall);

        // Don't create decorative chips - we'll create player stacks dynamically
    }

    createTextLabel(text, fontSize = 64) {
        const canvas = document.createElement('canvas');
        canvas.width = 256;
        canvas.height = 128;
        const ctx = canvas.getContext('2d');

        // Background
        ctx.fillStyle = 'rgba(0, 0, 0, 0.7)';
        ctx.roundRect(10, 10, canvas.width - 20, canvas.height - 20, 10);
        ctx.fill();

        // Border
        ctx.strokeStyle = '#ffd700';
        ctx.lineWidth = 4;
        ctx.roundRect(10, 10, canvas.width - 20, canvas.height - 20, 10);
        ctx.stroke();

        // Text
        ctx.font = `bold ${fontSize}px Arial`;
        ctx.fillStyle = '#ffffff';
        ctx.textAlign = 'center';
        ctx.textBaseline = 'middle';
        ctx.fillText(text, canvas.width / 2, canvas.height / 2);

        const texture = new THREE.CanvasTexture(canvas);
        const material = new THREE.SpriteMaterial({ map: texture, transparent: true });
        const sprite = new THREE.Sprite(material);
        sprite.scale.set(2, 1, 1);

        return sprite;
    }

    createChipStack(amount, x, y, z) {
        const group = new THREE.Group();

        // Chip denominations with colors (standard casino colors)
        const chipTypes = [
            { value: 100, color: 0x000000, count: 0 }, // Black - $100
            { value: 25, color: 0x00ff00, count: 0 },  // Green - $25
            { value: 5, color: 0xff0000, count: 0 },   // Red - $5
            { value: 1, color: 0xffffff, count: 0 }    // White - $1
        ];

        // Calculate chip breakdown
        let remaining = amount;
        for (const chipType of chipTypes) {
            chipType.count = Math.floor(remaining / chipType.value);
            remaining -= chipType.count * chipType.value;
        }

        // Create stacks (max 10 chips per stack)
        let currentHeight = 0;
        for (const chipType of chipTypes) {
            for (let i = 0; i < chipType.count; i++) {
                const chipGeometry = new THREE.CylinderGeometry(0.4, 0.4, 0.12, 32);
                const chipMaterial = new THREE.MeshStandardMaterial({
                    color: chipType.color,
                    roughness: 0.4,
                    metalness: 0.3
                });
                const chip = new THREE.Mesh(chipGeometry, chipMaterial);
                chip.position.y = currentHeight * 0.13;
                chip.castShadow = true;
                group.add(chip);

                // White edge detail (except for white chips)
                if (chipType.color !== 0xffffff) {
                    const edgeGeometry = new THREE.CylinderGeometry(0.42, 0.42, 0.03, 32);
                    const edgeMaterial = new THREE.MeshStandardMaterial({
                        color: 0xffffff,
                        roughness: 0.3
                    });
                    const edgeRing = new THREE.Mesh(edgeGeometry, edgeMaterial);
                    edgeRing.position.y = currentHeight * 0.13;
                    group.add(edgeRing);
                }

                currentHeight++;

                // Start new stack if too tall
                if (currentHeight >= 10) {
                    currentHeight = 0;
                }
            }
        }

        group.position.set(x, y, z);
        return group;
    }

    createDogPlayers() {
        // Create 4 cartoon dog players - LucasArts style
        const dogPositions = [
            { x: 0, z: -10, rotation: 0, color: 0xd2691e, name: "Buddy" },      // Chocolate brown
            { x: 9, z: 0, rotation: Math.PI / 2, color: 0xf4a460, name: "Rex" },   // Sandy brown
            { x: 0, z: 10, rotation: Math.PI, color: 0x708090, name: "Duke" },     // Slate gray
            { x: -9, z: 0, rotation: -Math.PI / 2, color: 0xffe4b5, name: "Spot" } // Golden
        ];

        dogPositions.forEach(pos => {
            const dog = this.createCartoonDog(pos.color, pos.name);
            dog.position.set(pos.x, 1, pos.z);
            dog.rotation.y = pos.rotation;
            this.scene.add(dog);
        });
    }

    createCartoonDog(color, name) {
        const group = new THREE.Group();

        // Body (rounded, cartoon style)
        const bodyGeometry = new THREE.CapsuleGeometry(0.6, 1.0, 8, 16);
        const bodyMaterial = new THREE.MeshStandardMaterial({
            color: color,
            roughness: 0.6,
            metalness: 0.1
        });
        const body = new THREE.Mesh(bodyGeometry, bodyMaterial);
        body.castShadow = true;
        group.add(body);

        // Head (sphere)
        const headGeometry = new THREE.SphereGeometry(0.6, 32, 32);
        const head = new THREE.Mesh(headGeometry, bodyMaterial);
        head.position.set(0, 1.2, 0.3);
        head.castShadow = true;
        head.scale.set(1, 1, 1.1); // Slightly elongated
        group.add(head);

        // Snout (smaller sphere)
        const snoutGeometry = new THREE.SphereGeometry(0.35, 32, 32);
        const snoutColor = color * 0.7;
        const snoutMaterial = new THREE.MeshStandardMaterial({
            color: snoutColor > 0x000000 ? snoutColor : 0x8b6347,
            roughness: 0.7
        });
        const snout = new THREE.Mesh(snoutGeometry, snoutMaterial);
        snout.position.set(0, 1.0, 0.8);
        snout.scale.set(0.8, 0.7, 1.2);
        snout.castShadow = true;
        group.add(snout);

        // Nose (black sphere)
        const noseGeometry = new THREE.SphereGeometry(0.12, 16, 16);
        const noseMaterial = new THREE.MeshStandardMaterial({
            color: 0x000000,
            roughness: 0.3
        });
        const nose = new THREE.Mesh(noseGeometry, noseMaterial);
        nose.position.set(0, 1.0, 1.2);
        group.add(nose);

        // Ears (floppy, adventure game style)
        const earGeometry = new THREE.SphereGeometry(0.3, 16, 16);
        const leftEar = new THREE.Mesh(earGeometry, bodyMaterial);
        leftEar.position.set(-0.5, 1.5, 0.2);
        leftEar.rotation.z = -0.5;
        leftEar.scale.set(0.7, 1.4, 0.5);
        leftEar.castShadow = true;
        group.add(leftEar);

        const rightEar = new THREE.Mesh(earGeometry, bodyMaterial);
        rightEar.position.set(0.5, 1.5, 0.2);
        rightEar.rotation.z = 0.5;
        rightEar.scale.set(0.7, 1.4, 0.5);
        rightEar.castShadow = true;
        group.add(rightEar);

        // Eyes (large, cartoon style with highlights)
        const eyeWhiteGeometry = new THREE.SphereGeometry(0.15, 16, 16);
        const eyeWhiteMaterial = new THREE.MeshStandardMaterial({
            color: 0xffffff,
            roughness: 0.2
        });
        const leftEyeWhite = new THREE.Mesh(eyeWhiteGeometry, eyeWhiteMaterial);
        leftEyeWhite.position.set(-0.25, 1.3, 0.85);
        group.add(leftEyeWhite);

        const rightEyeWhite = new THREE.Mesh(eyeWhiteGeometry, eyeWhiteMaterial);
        rightEyeWhite.position.set(0.25, 1.3, 0.85);
        group.add(rightEyeWhite);

        // Pupils
        const pupilGeometry = new THREE.SphereGeometry(0.08, 16, 16);
        const pupilMaterial = new THREE.MeshBasicMaterial({ color: 0x000000 });
        const leftPupil = new THREE.Mesh(pupilGeometry, pupilMaterial);
        leftPupil.position.set(-0.25, 1.3, 0.95);
        group.add(leftPupil);

        const rightPupil = new THREE.Mesh(pupilGeometry, pupilMaterial);
        rightPupil.position.set(0.25, 1.3, 0.95);
        group.add(rightPupil);

        // Eye highlights (shiny cartoon eyes)
        const highlightGeometry = new THREE.SphereGeometry(0.04, 8, 8);
        const highlightMaterial = new THREE.MeshBasicMaterial({
            color: 0xffffff,
            transparent: true,
            opacity: 0.9
        });
        const leftHighlight = new THREE.Mesh(highlightGeometry, highlightMaterial);
        leftHighlight.position.set(-0.22, 1.35, 1.0);
        group.add(leftHighlight);

        const rightHighlight = new THREE.Mesh(highlightGeometry, highlightMaterial);
        rightHighlight.position.set(0.28, 1.35, 1.0);
        group.add(rightHighlight);

        return group;
    }

    createCard(suit, rank, position = { x: 0, y: 0, z: 0 }, rotation = { x: 0, y: 0, z: 0 }) {
        const cardGroup = new THREE.Group();

        // Convert numeric rank to display value
        const displayRank = this.getDisplayRank(rank);

        // Card dimensions
        const width = 1.5;
        const height = 2.1;
        const depth = 0.05;

        // Card base
        const cardGeometry = new THREE.BoxGeometry(width, height, depth);
        const roundedGeometry = this.createRoundedBoxGeometry(width, height, depth, 0.1);

        // Front face (white with suit/rank)
        const frontMaterial = new THREE.MeshStandardMaterial({
            color: 0xffffff,
            roughness: 0.3,
            metalness: 0.1
        });

        // Back face (card back design)
        const backMaterial = new THREE.MeshStandardMaterial({
            color: 0x1e40af,
            roughness: 0.3,
            metalness: 0.1
        });

        // Create card with different materials for front and back
        const materials = [
            new THREE.MeshStandardMaterial({ color: 0xffffff, roughness: 0.3 }), // sides
            new THREE.MeshStandardMaterial({ color: 0xffffff, roughness: 0.3 }),
            new THREE.MeshStandardMaterial({ color: 0xffffff, roughness: 0.3 }),
            new THREE.MeshStandardMaterial({ color: 0xffffff, roughness: 0.3 }),
            frontMaterial, // front
            backMaterial   // back
        ];

        const card = new THREE.Mesh(cardGeometry, materials);
        card.castShadow = true;
        card.receiveShadow = true;

        // Draw traditional playing card design
        const canvas = document.createElement('canvas');
        canvas.width = 256;
        canvas.height = 384;
        const ctx = canvas.getContext('2d');

        // Draw card front - clean white
        ctx.fillStyle = '#ffffff';
        ctx.fillRect(0, 0, canvas.width, canvas.height);

        // Simple border
        ctx.strokeStyle = '#cccccc';
        ctx.lineWidth = 2;
        ctx.strokeRect(1, 1, canvas.width - 2, canvas.height - 2);

        const suitSymbols = {
            'Hearts': '♥',
            'Diamonds': '♦',
            'Clubs': '♣',
            'Spades': '♠'
        };

        const suitColors = {
            'Hearts': '#dc143c',  // Red
            'Diamonds': '#dc143c',
            'Clubs': '#000000',   // Black
            'Spades': '#000000'
        };

        const color = suitColors[suit] || '#000000';
        const symbol = suitSymbols[suit] || '?';

        // Draw corners (rank + small suit)
        ctx.fillStyle = color;
        ctx.textAlign = 'center';
        ctx.textBaseline = 'middle';

        // Top-left corner
        ctx.font = 'bold 32px Arial';
        ctx.fillText(displayRank, 28, 30);
        ctx.font = '24px serif';
        ctx.fillText(symbol, 28, 55);

        // Bottom-right corner (rotated)
        ctx.save();
        ctx.translate(canvas.width - 28, canvas.height - 30);
        ctx.rotate(Math.PI);
        ctx.font = 'bold 32px Arial';
        ctx.fillText(displayRank, 0, 0);
        ctx.font = '24px serif';
        ctx.fillText(symbol, 0, 25);
        ctx.restore();

        // Draw center suit patterns based on rank
        this.drawCardCenter(ctx, canvas.width, canvas.height, rank, symbol, color);

        const texture = new THREE.CanvasTexture(canvas);
        frontMaterial.map = texture;
        frontMaterial.needsUpdate = true;

        // Create solid blue card back
        const backCanvas = document.createElement('canvas');
        backCanvas.width = 256;
        backCanvas.height = 384;
        const backCtx = backCanvas.getContext('2d');

        // Solid blue background
        backCtx.fillStyle = '#1e40af';
        backCtx.fillRect(0, 0, backCanvas.width, backCanvas.height);

        const backTexture = new THREE.CanvasTexture(backCanvas);
        backMaterial.map = backTexture;
        backMaterial.needsUpdate = true;

        cardGroup.add(card);
        cardGroup.position.set(position.x, position.y, position.z);
        cardGroup.rotation.set(rotation.x, rotation.y, rotation.z);

        // Store metadata
        cardGroup.userData = { suit, rank };

        return cardGroup;
    }

    drawCardCenter(ctx, width, height, rank, symbol, color) {
        const centerX = width / 2;
        const centerY = height / 2;

        ctx.fillStyle = color;
        ctx.textAlign = 'center';
        ctx.textBaseline = 'middle';

        // Convert rank to number if it's a string
        const numericRank = typeof rank === 'string' ? parseInt(rank) : rank;

        if (numericRank === 1) {
            // Ace - single large centered suit
            ctx.font = '120px serif';
            ctx.fillText(symbol, centerX, centerY);
        } else if (numericRank >= 2 && numericRank <= 10) {
            // Number cards - draw multiple suits in traditional patterns
            this.drawNumberCardPattern(ctx, width, height, numericRank, symbol, color);
        } else if (numericRank === 11) {
            // Jack - simplified illustrated character
            this.drawFaceCard(ctx, width, height, 'J', symbol, color);
        } else if (numericRank === 12) {
            // Queen - simplified illustrated character
            this.drawFaceCard(ctx, width, height, 'Q', symbol, color);
        } else if (numericRank === 13) {
            // King - simplified illustrated character
            this.drawFaceCard(ctx, width, height, 'K', symbol, color);
        }
    }

    drawNumberCardPattern(ctx, width, height, rank, symbol, color) {
        const centerX = width / 2;
        const centerY = height / 2;
        const symbolSize = 48;
        const spacing = 60;

        ctx.font = `${symbolSize}px serif`;
        ctx.fillStyle = color;

        // Traditional pip arrangements for each rank
        const positions = [];

        if (rank === 2) {
            positions.push({ x: centerX, y: 100 });
            positions.push({ x: centerX, y: height - 100 });
        } else if (rank === 3) {
            positions.push({ x: centerX, y: 100 });
            positions.push({ x: centerX, y: centerY });
            positions.push({ x: centerX, y: height - 100 });
        } else if (rank === 4) {
            positions.push({ x: centerX - 40, y: 100 });
            positions.push({ x: centerX + 40, y: 100 });
            positions.push({ x: centerX - 40, y: height - 100 });
            positions.push({ x: centerX + 40, y: height - 100 });
        } else if (rank === 5) {
            positions.push({ x: centerX - 40, y: 100 });
            positions.push({ x: centerX + 40, y: 100 });
            positions.push({ x: centerX, y: centerY });
            positions.push({ x: centerX - 40, y: height - 100 });
            positions.push({ x: centerX + 40, y: height - 100 });
        } else if (rank === 6) {
            positions.push({ x: centerX - 40, y: 100 });
            positions.push({ x: centerX + 40, y: 100 });
            positions.push({ x: centerX - 40, y: centerY });
            positions.push({ x: centerX + 40, y: centerY });
            positions.push({ x: centerX - 40, y: height - 100 });
            positions.push({ x: centerX + 40, y: height - 100 });
        } else if (rank === 7) {
            positions.push({ x: centerX - 40, y: 100 });
            positions.push({ x: centerX + 40, y: 100 });
            positions.push({ x: centerX, y: 150 });
            positions.push({ x: centerX - 40, y: centerY });
            positions.push({ x: centerX + 40, y: centerY });
            positions.push({ x: centerX - 40, y: height - 100 });
            positions.push({ x: centerX + 40, y: height - 100 });
        } else if (rank === 8) {
            positions.push({ x: centerX - 40, y: 100 });
            positions.push({ x: centerX + 40, y: 100 });
            positions.push({ x: centerX, y: 150 });
            positions.push({ x: centerX - 40, y: centerY });
            positions.push({ x: centerX + 40, y: centerY });
            positions.push({ x: centerX, y: height - 150 });
            positions.push({ x: centerX - 40, y: height - 100 });
            positions.push({ x: centerX + 40, y: height - 100 });
        } else if (rank === 9) {
            positions.push({ x: centerX - 40, y: 100 });
            positions.push({ x: centerX + 40, y: 100 });
            positions.push({ x: centerX - 40, y: 160 });
            positions.push({ x: centerX + 40, y: 160 });
            positions.push({ x: centerX, y: centerY });
            positions.push({ x: centerX - 40, y: height - 160 });
            positions.push({ x: centerX + 40, y: height - 160 });
            positions.push({ x: centerX - 40, y: height - 100 });
            positions.push({ x: centerX + 40, y: height - 100 });
        } else if (rank === 10) {
            positions.push({ x: centerX - 40, y: 100 });
            positions.push({ x: centerX + 40, y: 100 });
            positions.push({ x: centerX, y: 140 });
            positions.push({ x: centerX - 40, y: 180 });
            positions.push({ x: centerX + 40, y: 180 });
            positions.push({ x: centerX - 40, y: height - 180 });
            positions.push({ x: centerX + 40, y: height - 180 });
            positions.push({ x: centerX, y: height - 140 });
            positions.push({ x: centerX - 40, y: height - 100 });
            positions.push({ x: centerX + 40, y: height - 100 });
        }

        // Draw all symbols
        positions.forEach(pos => {
            ctx.fillText(symbol, pos.x, pos.y);
        });
    }

    drawFaceCard(ctx, width, height, face, symbol, color) {
        const centerX = width / 2;
        const centerY = height / 2;

        // Draw a simplified face card design
        ctx.fillStyle = color;

        // Large centered suit symbol
        ctx.font = '80px serif';
        ctx.textAlign = 'center';
        ctx.textBaseline = 'middle';
        ctx.fillText(symbol, centerX, centerY);

        // Draw decorative border around center
        ctx.strokeStyle = color;
        ctx.lineWidth = 3;
        ctx.strokeRect(width * 0.25, height * 0.25, width * 0.5, height * 0.5);

        // Small face letter at top and bottom
        ctx.font = 'bold 48px Arial';
        ctx.fillText(face, centerX, 120);

        // Rotated face letter at bottom
        ctx.save();
        ctx.translate(centerX, height - 120);
        ctx.rotate(Math.PI);
        ctx.fillText(face, 0, 0);
        ctx.restore();
    }

    createRoundedBoxGeometry(width, height, depth, radius) {
        // For simplicity, using regular box geometry
        // In production, you might want to use ExtrudeGeometry with rounded corners
        return new THREE.BoxGeometry(width, height, depth);
    }

    getDisplayRank(rank) {
        // Convert numeric rank to display value
        // 1 = Ace, 11 = Jack, 12 = Queen, 13 = King
        if (typeof rank === 'number') {
            switch(rank) {
                case 1: return 'A';
                case 11: return 'J';
                case 12: return 'Q';
                case 13: return 'K';
                default: return rank.toString();
            }
        }
        // If it's already a string (like from the API), handle it
        if (typeof rank === 'string') {
            const num = parseInt(rank);
            if (!isNaN(num)) {
                return this.getDisplayRank(num);
            }
        }
        return rank;
    }

    createSampleCards() {
        // Create a few sample cards in a fan layout
        const suits = ['Hearts', 'Diamonds', 'Clubs', 'Spades'];
        const ranks = ['A', '2', '3', '4', '5', '6', '7', '8', '9', '10', 'J', 'Q', 'K'];

        // Create a hand of 5 cards
        for (let i = 0; i < 5; i++) {
            const suit = suits[i % suits.length];
            const rank = ranks[i];

            const angle = (i - 2) * 0.2; // Fan out from center
            const x = (i - 2) * 2;
            const z = Math.abs(i - 2) * -0.5;

            const card = this.createCard(suit, rank,
                { x, y: 0.5, z },
                { x: -Math.PI / 12, y: angle, z: 0 }
            );

            this.scene.add(card);
            this.cards.push(card);
        }
    }

    addCard(suit, rank, position, rotation) {
        const card = this.createCard(suit, rank, position, rotation);
        this.scene.add(card);
        this.cards.push(card);
        return card;
    }

    removeCard(card) {
        const index = this.cards.indexOf(card);
        if (index > -1) {
            this.cards.splice(index, 1);
            this.scene.remove(card);
        }
    }

    clearCards() {
        this.cards.forEach(card => this.scene.remove(card));
        this.cards = [];
    }

    animateCardDeal(card, targetPosition, duration = 1000) {
        const startPosition = { ...card.position };
        const startTime = Date.now();

        const animate = () => {
            const elapsed = Date.now() - startTime;
            const progress = Math.min(elapsed / duration, 1);

            // Ease out cubic
            const eased = 1 - Math.pow(1 - progress, 3);

            card.position.x = startPosition.x + (targetPosition.x - startPosition.x) * eased;
            card.position.y = startPosition.y + (targetPosition.y - startPosition.y) * eased;
            card.position.z = startPosition.z + (targetPosition.z - startPosition.z) * eased;

            if (progress < 1) {
                requestAnimationFrame(animate);
            }
        };

        animate();
    }

    onWindowResize() {
        const width = this.container.clientWidth;
        const height = this.container.clientHeight;

        this.camera.aspect = width / height;
        this.camera.updateProjectionMatrix();

        this.renderer.setSize(width, height);

        if (this.composer) {
            this.composer.setSize(width, height);
        }
    }

    animate() {
        this.animationId = requestAnimationFrame(() => this.animate());

        // Update controls (for damping)
        if (this.controls) {
            this.controls.update();
        }

        // Render normally (no post-processing)
        this.renderer.render(this.scene, this.camera);
    }

    // Poker game methods
    shuffleCards() {
        console.log('Shuffling cards animation');
        // Simple shuffle animation - just clear and animate a deck
        this.clearCards();

        // Create a deck visualization at center
        for (let i = 0; i < 5; i++) {
            const card = this.createCard('Spades', '?',
                { x: 0, y: 0.5 + i * 0.05, z: 0 },
                { x: -Math.PI / 2, y: 0, z: 0 }
            );
            this.scene.add(card);
            this.cards.push(card);
        }
    }

    dealCard(card, position, index) {
        // Position mappings for players - cards flat on table in front of each dog
        // All cards at y: 0.25 (on table surface)
        // Cards laid flat (rotation x: -π/2)
        const positions = {
            'player': {
                x: (index - 0.5) * 1.8,
                y: 0.25,
                z: -7,
                rotation: { x: -Math.PI / 2, y: 0, z: 0 } // Flat on table
            },
            'opponent0': {
                x: 6.5,
                y: 0.25,
                z: (index - 0.5) * 1.8,
                rotation: { x: -Math.PI / 2, y: 0, z: 0 } // Flat on table
            },
            'opponent1': {
                x: (0.5 - index) * 1.8,
                y: 0.25,
                z: 7,
                rotation: { x: -Math.PI / 2, y: 0, z: 0 } // Flat on table
            },
            'opponent2': {
                x: -6.5,
                y: 0.25,
                z: (0.5 - index) * 1.8,
                rotation: { x: -Math.PI / 2, y: 0, z: 0 } // Flat on table
            },
            'opponent3': {
                x: 4.5,
                y: 0.25,
                z: -5 + (index - 0.5) * 1.8,
                rotation: { x: -Math.PI / 2, y: 0, z: 0 }
            },
            'opponent4': {
                x: 4.5,
                y: 0.25,
                z: 5 + (index - 0.5) * 1.8,
                rotation: { x: -Math.PI / 2, y: 0, z: 0 }
            },
            'opponent5': {
                x: -4.5,
                y: 0.25,
                z: 5 + (index - 0.5) * 1.8,
                rotation: { x: -Math.PI / 2, y: 0, z: 0 }
            },
            'opponent6': {
                x: -4.5,
                y: 0.25,
                z: -5 + (index - 0.5) * 1.8,
                rotation: { x: -Math.PI / 2, y: 0, z: 0 }
            }
        };

        const pos = positions[position] || positions['player'];
        const finalPos = { x: pos.x, y: pos.y, z: pos.z };

        // Create card (null means face down)
        const cardObj = card
            ? this.createCard(card.suit, card.rank, finalPos, pos.rotation)
            : this.createCard('Back', '?', finalPos, pos.rotation);

        // Start from center and animate to position
        cardObj.position.set(0, 5, 0);
        cardObj.rotation.set(pos.rotation.x, pos.rotation.y, pos.rotation.z);

        this.scene.add(cardObj);
        this.cards.push(cardObj);

        // Animate card to final position
        this.animateCardDeal(cardObj, finalPos, 500);
    }

    revealCommunityCards(cards) {
        console.log('Revealing community cards:', cards);

        // Don't clear - just add new cards to the right
        const existingCount = this.cards.filter(c => c.userData.isCommunityCard).length;

        // Calculate positions - all cards in a row, centered
        const totalCards = existingCount + cards.length;
        const spacing = 1.7;
        const startX = -(totalCards - 1) * spacing / 2;

        // Reposition existing community cards if any
        let existingIndex = 0;
        this.cards.forEach(card => {
            if (card.userData.isCommunityCard) {
                const x = startX + existingIndex * spacing;
                card.position.x = x;
                existingIndex++;
            }
        });

        // Add new cards
        cards.forEach((card, index) => {
            const cardIndex = existingCount + index;
            const x = startX + cardIndex * spacing;
            const cardObj = this.createCard(card.suit, card.rank,
                { x, y: 0.2, z: 0 },
                { x: -Math.PI / 2, y: 0, z: 0 }
            );

            // Mark as community card
            cardObj.userData.isCommunityCard = true;

            // Start from above
            cardObj.position.y = 3;

            this.scene.add(cardObj);
            this.cards.push(cardObj);

            // Animate down
            setTimeout(() => {
                this.animateCardDeal(cardObj, { x, y: 0.2, z: 0 }, 500);
            }, index * 300);
        });
    }

    clearCommunityCards() {
        // Remove only community cards from the scene
        this.cards = this.cards.filter(card => {
            if (card.userData.isCommunityCard) {
                this.scene.remove(card);
                return false;
            }
            return true;
        });
    }

    addDogPlayer(playerIndex) {
        console.log('Add dog player:', playerIndex);

        // Dog positions and colors for up to 8 players
        // All dogs face the center (table), so rotation points toward (0,0)
        const dogConfigs = [
            { x: 0, z: -10, rotation: 0, color: 0xd2691e, name: "Buddy" },           // Position 0 (front/south - player)
            { x: 9, z: 0, rotation: -Math.PI / 2, color: 0xf4a460, name: "Rex" },    // Position 1 (right/east)
            { x: 0, z: 10, rotation: Math.PI, color: 0x708090, name: "Duke" },       // Position 2 (back/north)
            { x: -9, z: 0, rotation: Math.PI / 2, color: 0xffe4b5, name: "Spot" },   // Position 3 (left/west)
            { x: 6.5, z: -6.5, rotation: -Math.PI / 4, color: 0x8b4513, name: "Max" },     // Position 4 (SE)
            { x: 6.5, z: 6.5, rotation: -3 * Math.PI / 4, color: 0xdaa520, name: "Bella" }, // Position 5 (NE)
            { x: -6.5, z: 6.5, rotation: 3 * Math.PI / 4, color: 0xa0522d, name: "Charlie" }, // Position 6 (NW)
            { x: -6.5, z: -6.5, rotation: Math.PI / 4, color: 0xcd853f, name: "Luna" }      // Position 7 (SW)
        ];

        if (playerIndex >= dogConfigs.length) return;

        const config = dogConfigs[playerIndex];
        const dog = this.createCartoonDog(config.color, config.name);
        dog.position.set(config.x, 1, config.z);
        dog.rotation.y = config.rotation;
        this.scene.add(dog);
        this.dogPlayers.push(dog);

        // If this is the first dog (the player), update camera position
        if (playerIndex === 0) {
            this.setCameraToPlayerView(config);
        }
    }

    setCameraToPlayerView(playerConfig) {
        // Position camera behind and above the player dog
        this.camera.position.set(playerConfig.x, 8, playerConfig.z - 5);
        this.camera.lookAt(0, 0, 0);

        // Update controls target
        if (this.controls) {
            this.controls.target.set(0, 0, 0);
            this.controls.update();
        }
    }

    clearDogPlayers() {
        this.dogPlayers.forEach(dog => this.scene.remove(dog));
        this.dogPlayers = [];
    }

    setPlayerCount(count) {
        // Clear existing dogs
        this.clearDogPlayers();

        // Add dogs for each player
        for (let i = 0; i < count; i++) {
            this.addDogPlayer(i);
        }
    }

    updatePlayerStack(playerIndex, stackSize) {
        // Remove old stack if exists
        if (this.playerChipStacks[playerIndex]) {
            this.scene.remove(this.playerChipStacks[playerIndex]);
        }
        if (this.playerStackLabels[playerIndex]) {
            this.scene.remove(this.playerStackLabels[playerIndex]);
        }

        // Skip if stack is 0 or less
        if (stackSize <= 0) {
            this.playerChipStacks[playerIndex] = null;
            this.playerStackLabels[playerIndex] = null;
            return;
        }

        // Get dog positions
        const dogConfigs = [
            { x: 0, z: -10 },      // Player
            { x: 9, z: 0 },        // East
            { x: 0, z: 10 },       // North
            { x: -9, z: 0 },       // West
            { x: 6.5, z: -6.5 },   // SE
            { x: 6.5, z: 6.5 },    // NE
            { x: -6.5, z: 6.5 },   // NW
            { x: -6.5, z: -6.5 }   // SW
        ];

        if (playerIndex >= dogConfigs.length) return;

        const config = dogConfigs[playerIndex];

        // Position chips slightly to the side of the dog
        const chipX = config.x + (config.x > 0 ? -1.5 : config.x < 0 ? 1.5 : 1.5);
        const chipZ = config.z + (config.z > 0 ? -1.5 : config.z < 0 ? 1.5 : -1.5);

        const chipStack = this.createChipStack(stackSize, chipX, 0.2, chipZ);
        this.scene.add(chipStack);
        this.playerChipStacks[playerIndex] = chipStack;

        // Add text label above chips
        const label = this.createTextLabel(`$${stackSize}`);
        label.position.set(chipX, 2.5, chipZ);
        this.scene.add(label);
        this.playerStackLabels[playerIndex] = label;
    }

    updatePlayerBet(playerIndex, betAmount) {
        // Remove old bet if exists
        if (this.playerBets[playerIndex]) {
            this.scene.remove(this.playerBets[playerIndex]);
        }
        if (this.playerBetLabels[playerIndex]) {
            this.scene.remove(this.playerBetLabels[playerIndex]);
        }

        // Skip if bet is 0
        if (betAmount <= 0) {
            this.playerBets[playerIndex] = null;
            this.playerBetLabels[playerIndex] = null;
            return;
        }

        // Bet positions - closer to center than player stacks
        const betConfigs = [
            { x: 0, z: -4.5 },      // Player
            { x: 4.5, z: 0 },       // East
            { x: 0, z: 4.5 },       // North
            { x: -4.5, z: 0 },      // West
            { x: 3.2, z: -3.2 },    // SE
            { x: 3.2, z: 3.2 },     // NE
            { x: -3.2, z: 3.2 },    // NW
            { x: -3.2, z: -3.2 }    // SW
        ];

        if (playerIndex >= betConfigs.length) return;

        const config = betConfigs[playerIndex];

        // Create bet chips on table
        const betStack = this.createChipStack(betAmount, config.x, 0.2, config.z);
        this.scene.add(betStack);
        this.playerBets[playerIndex] = betStack;

        // Add label
        const label = this.createTextLabel(`$${betAmount}`, 48);
        label.position.set(config.x, 1.5, config.z);
        label.scale.set(1.5, 0.75, 1);
        this.scene.add(label);
        this.playerBetLabels[playerIndex] = label;
    }

    clearAllBets() {
        // Clear all player bet chips and labels
        this.playerBets.forEach(bet => {
            if (bet) this.scene.remove(bet);
        });
        this.playerBetLabels.forEach(label => {
            if (label) this.scene.remove(label);
        });
        this.playerBets = [];
        this.playerBetLabels = [];
    }

    updatePot(potSize) {
        // Remove old pot if exists
        if (this.potChips) {
            this.scene.remove(this.potChips);
            this.potChips = null;
        }
        if (this.potLabel) {
            this.scene.remove(this.potLabel);
            this.potLabel = null;
        }

        // Skip if pot is 0
        if (potSize <= 0) {
            return;
        }

        // Create pot on the table (not floating)
        const potStack = this.createChipStack(potSize, 0, 0.2, 0);
        this.scene.add(potStack);
        this.potChips = potStack;

        // Add "POT: $X" label above chips
        const label = this.createTextLabel(`POT: $${potSize}`, 56);
        label.position.set(0, 2.5, 0);
        label.scale.set(2.5, 1.25, 1);
        this.scene.add(label);
        this.potLabel = label;
    }

    revealAllCards(allPlayersCards) {
        // allPlayersCards is an array of {playerIndex, cards}
        // We'll replace existing face-down cards with face-up versions

        // Save community cards
        const communityCards = this.cards.filter(c => c.userData.isCommunityCard);

        // Clear all non-community cards
        this.cards = this.cards.filter(card => {
            if (!card.userData.isCommunityCard) {
                this.scene.remove(card);
                return false;
            }
            return true;
        });

        // Deal all cards face-up
        allPlayersCards.forEach(playerCards => {
            const position = playerCards.playerIndex === 0 ? 'player' : `opponent${playerCards.playerIndex - 1}`;

            if (playerCards.cards && playerCards.cards.length > 0) {
                playerCards.cards.forEach((card, index) => {
                    setTimeout(() => {
                        this.dealCard(card, position, index);
                    }, index * 100);
                });
            }
        });
    }

    showWinner(winnerInfo) {
        console.log('showWinner called with:', winnerInfo);
        // Winner announcement is now handled by HTML panel in main.js
        // This method is kept for compatibility but doesn't render in 3D anymore
        return winnerInfo;
    }

    createWinnerLabel(text, fontSize, color) {
        const canvas = document.createElement('canvas');
        canvas.width = 1024;
        canvas.height = 128;
        const ctx = canvas.getContext('2d');

        // Background with gradient
        const gradient = ctx.createLinearGradient(0, 0, 0, canvas.height);
        gradient.addColorStop(0, 'rgba(0, 0, 0, 0.9)');
        gradient.addColorStop(1, 'rgba(40, 40, 40, 0.9)');
        ctx.fillStyle = gradient;
        ctx.roundRect(10, 10, canvas.width - 20, canvas.height - 20, 15);
        ctx.fill();

        // Golden border
        ctx.strokeStyle = '#ffd700';
        ctx.lineWidth = 6;
        ctx.roundRect(10, 10, canvas.width - 20, canvas.height - 20, 15);
        ctx.stroke();

        // Text with glow effect
        ctx.shadowColor = color;
        ctx.shadowBlur = 20;
        ctx.font = `bold ${fontSize}px Arial`;
        ctx.fillStyle = color;
        ctx.textAlign = 'center';
        ctx.textBaseline = 'middle';
        ctx.fillText(text, canvas.width / 2, canvas.height / 2);

        const texture = new THREE.CanvasTexture(canvas);
        const material = new THREE.SpriteMaterial({
            map: texture,
            transparent: true,
            depthTest: false,
            depthWrite: false
        });
        const sprite = new THREE.Sprite(material);

        return sprite;
    }

    createRankingLabel(text, fontSize, color, isWinner) {
        const canvas = document.createElement('canvas');
        canvas.width = 1024;
        canvas.height = 96;
        const ctx = canvas.getContext('2d');

        // Background
        ctx.fillStyle = isWinner ? 'rgba(255, 215, 0, 0.3)' : 'rgba(0, 0, 0, 0.7)';
        ctx.roundRect(10, 10, canvas.width - 20, canvas.height - 20, 10);
        ctx.fill();

        // Border
        ctx.strokeStyle = isWinner ? '#ffd700' : '#666666';
        ctx.lineWidth = isWinner ? 4 : 2;
        ctx.roundRect(10, 10, canvas.width - 20, canvas.height - 20, 10);
        ctx.stroke();

        // Text
        ctx.font = `${isWinner ? 'bold' : ''} ${fontSize}px Arial`;
        ctx.fillStyle = color;
        ctx.textAlign = 'center';
        ctx.textBaseline = 'middle';

        if (isWinner) {
            ctx.shadowColor = color;
            ctx.shadowBlur = 15;
        }

        ctx.fillText(text, canvas.width / 2, canvas.height / 2);

        const texture = new THREE.CanvasTexture(canvas);
        const material = new THREE.SpriteMaterial({
            map: texture,
            transparent: true,
            depthTest: false,
            depthWrite: false
        });
        const sprite = new THREE.Sprite(material);

        return sprite;
    }

    markPlayerAsFolded(playerIndex) {
        // Remove any existing fold label
        if (this.playerFoldLabels[playerIndex]) {
            this.scene.remove(this.playerFoldLabels[playerIndex]);
        }

        // Get player positions
        const dogConfigs = [
            { x: 0, z: -10 },      // Player
            { x: 9, z: 0 },        // East
            { x: 0, z: 10 },       // North
            { x: -9, z: 0 },       // West
            { x: 6.5, z: -6.5 },   // SE
            { x: 6.5, z: 6.5 },    // NE
            { x: -6.5, z: 6.5 },   // NW
            { x: -6.5, z: -6.5 }   // SW
        ];

        if (playerIndex >= dogConfigs.length) return;

        const config = dogConfigs[playerIndex];

        // Create "FOLDED" label with dark background
        const canvas = document.createElement('canvas');
        canvas.width = 256;
        canvas.height = 128;
        const ctx = canvas.getContext('2d');

        // Semi-transparent dark background
        ctx.fillStyle = 'rgba(0, 0, 0, 0.8)';
        ctx.roundRect(10, 10, canvas.width - 20, canvas.height - 20, 10);
        ctx.fill();

        // Red border
        ctx.strokeStyle = '#ff0000';
        ctx.lineWidth = 4;
        ctx.roundRect(10, 10, canvas.width - 20, canvas.height - 20, 10);
        ctx.stroke();

        // Text
        ctx.font = 'bold 48px Arial';
        ctx.fillStyle = '#ff4444';
        ctx.textAlign = 'center';
        ctx.textBaseline = 'middle';
        ctx.fillText('FOLDED', canvas.width / 2, canvas.height / 2);

        const texture = new THREE.CanvasTexture(canvas);
        const material = new THREE.SpriteMaterial({ map: texture, transparent: true });
        const sprite = new THREE.Sprite(material);
        sprite.scale.set(2, 1, 1);

        // Position above the dog
        sprite.position.set(config.x, 3, config.z);
        this.scene.add(sprite);
        this.playerFoldLabels[playerIndex] = sprite;

        // Dim the cards for this player
        this.cards.forEach(card => {
            // Check if this card belongs to this player based on position
            const cardPlayerIndex = this.getPlayerIndexFromCardPosition(card.position);
            if (cardPlayerIndex === playerIndex) {
                // Make cards semi-transparent
                card.traverse((child) => {
                    if (child.material) {
                        if (Array.isArray(child.material)) {
                            child.material.forEach(mat => {
                                mat.opacity = 0.3;
                                mat.transparent = true;
                            });
                        } else {
                            child.material.opacity = 0.3;
                            child.material.transparent = true;
                        }
                    }
                });
            }
        });
    }

    getPlayerIndexFromCardPosition(position) {
        // Determine which player a card belongs to based on its position
        // Player cards are at specific z positions
        if (Math.abs(position.z - (-7)) < 2 && Math.abs(position.x) < 2) return 0; // Player
        if (Math.abs(position.x - 6.5) < 2 && Math.abs(position.z) < 2) return 1; // East
        if (Math.abs(position.z - 7) < 2) return 2; // North
        if (Math.abs(position.x - (-6.5)) < 2 && Math.abs(position.z) < 2) return 3; // West
        if (Math.abs(position.x - 4.5) < 2 && position.z < 0) return 4; // SE
        if (Math.abs(position.x - 4.5) < 2 && position.z > 0) return 5; // NE
        if (Math.abs(position.x - (-4.5)) < 2 && position.z > 0) return 6; // NW
        if (Math.abs(position.x - (-4.5)) < 2 && position.z < 0) return 7; // SW
        return -1; // Not found
    }

    clearPlayerFoldLabel(playerIndex) {
        if (this.playerFoldLabels[playerIndex]) {
            this.scene.remove(this.playerFoldLabels[playerIndex]);
            this.playerFoldLabels[playerIndex] = null;
        }
    }

    clearAllFoldLabels() {
        this.playerFoldLabels.forEach(label => {
            if (label) this.scene.remove(label);
        });
        this.playerFoldLabels = [];
    }

    updateGameState(playerViewOfGame) {
        if (!playerViewOfGame) return;

        // Update player's stack (index 0 is always the player)
        this.updatePlayerStack(0, playerViewOfGame.stackSize);

        // Update player's current bet
        if (playerViewOfGame.currentBet !== undefined) {
            this.updatePlayerBet(0, playerViewOfGame.currentBet);
        }

        // Update other players' stacks and bets, and fold status
        if (playerViewOfGame.otherPlayers) {
            playerViewOfGame.otherPlayers.forEach((player, index) => {
                this.updatePlayerStack(index + 1, player.stackSize);
                if (player.currentBet !== undefined) {
                    this.updatePlayerBet(index + 1, player.currentBet);
                }

                // Show or hide fold label based on fold status
                if (player.hasFolded) {
                    this.markPlayerAsFolded(index + 1);
                } else {
                    this.clearPlayerFoldLabel(index + 1);
                }
            });
        }

        // Update pot
        this.updatePot(playerViewOfGame.potSize);
    }

    destroy() {
        if (this.animationId) {
            cancelAnimationFrame(this.animationId);
        }

        window.removeEventListener('resize', () => this.onWindowResize());

        if (this.controls) {
            this.controls.dispose();
        }

        if (this.renderer) {
            this.renderer.dispose();
            this.container.removeChild(this.renderer.domElement);
        }
    }
}
