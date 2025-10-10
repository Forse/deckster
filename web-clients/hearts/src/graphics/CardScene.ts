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

    public onCardClick?: (card: Card3D) => void;

    constructor(container: HTMLElement) {
        // Initialize scene
        this.scene = new THREE.Scene();
        this.scene.background = new THREE.Color(0x1a472a);

        // Initialize camera
        this.camera = new THREE.PerspectiveCamera(
            75,
            window.innerWidth / window.innerHeight,
            0.1,
            1000
        );
        this.camera.position.set(0, 10, 12);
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
        // Create table surface
        const tableGeometry = new THREE.CylinderGeometry(8, 8, 0.2, 32);
        const tableMaterial = new THREE.MeshStandardMaterial({
            color: 0x0a5a2a,
            roughness: 0.8,
            metalness: 0.1,
        });
        const table = new THREE.Mesh(tableGeometry, tableMaterial);
        table.position.y = -0.5;
        table.receiveShadow = true;
        this.scene.add(table);

        // Add table border
        const borderGeometry = new THREE.TorusGeometry(8, 0.15, 16, 32);
        const borderMaterial = new THREE.MeshStandardMaterial({ color: 0x8b4513 });
        const border = new THREE.Mesh(borderGeometry, borderMaterial);
        border.rotation.x = Math.PI / 2;
        border.position.y = -0.4;
        this.scene.add(border);
    }

    public addPlayerCards(cards: Card[]): void {
        // Clear existing cards
        this.clearPlayerCards();

        // Create 3D cards
        const cardCount = cards.length;
        const spacing = 1.5;
        const startX = -(cardCount - 1) * spacing / 2;

        cards.forEach((card, index) => {
            const position = new THREE.Vector3(
                startX + index * spacing,
                0,
                5
            );
            const card3D = new Card3D(card, position);
            this.playerCards.push(card3D);
            this.scene.add(card3D.mesh);
        });
    }

    public addTrickCard(card: Card, playerIndex: number): void {
        // Position cards in the center based on player position
        const positions = [
            new THREE.Vector3(0, 0, 2),      // South (current player)
            new THREE.Vector3(-2, 0, 0),     // West
            new THREE.Vector3(0, 0, -2),     // North
            new THREE.Vector3(2, 0, 0),      // East
        ];

        const position = positions[playerIndex % 4];
        const card3D = new Card3D(card, position);
        this.currentTrickCards.push(card3D);
        this.scene.add(card3D.mesh);
    }

    public clearTrick(): void {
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
        const cardCount = this.playerCards.length;
        const spacing = 1.5;
        const startX = -(cardCount - 1) * spacing / 2;

        this.playerCards.forEach((card, index) => {
            const targetPosition = new THREE.Vector3(
                startX + index * spacing,
                card.mesh.position.y,
                5
            );
            card.animateToPosition(targetPosition, 300);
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
        this.camera.aspect = window.innerWidth / window.innerHeight;
        this.camera.updateProjectionMatrix();
        this.renderer.setSize(window.innerWidth, window.innerHeight);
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
