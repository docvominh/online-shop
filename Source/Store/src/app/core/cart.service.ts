import { Injectable, computed, signal } from '@angular/core';

export interface CartItem {
    // Product id (a Guid from Product.Api).
    id: string;
    quantity: number;
}

// Kept in this browser until checkout; the cart page comes with the Order feature.
export const CART_STORAGE_KEY = 'current-cart';
export const MAX_QUANTITY = 1000;

@Injectable({ providedIn: 'root' })
export class CartService {
    private readonly state = signal<CartItem[]>(CartService.read());
    readonly items = this.state.asReadonly();
    readonly count = computed(() => this.state().length);

    constructor() {
        // Another tab changed the cart.
        window.addEventListener('storage', event => {
            if (event.key === CART_STORAGE_KEY) this.state.set(CartService.read());
        });
    }

    add(id: string, quantity: number): void {
        CartService.validate(quantity);
        const items = CartService.read();
        const existing = items.find(item => item.id === id);
        if (existing) existing.quantity = Math.min(MAX_QUANTITY, existing.quantity + quantity);
        else items.push({ id, quantity });
        this.write(items);
    }

    setQuantity(id: string, quantity: number): void {
        CartService.validate(quantity);
        this.write(CartService.read().map(item => (item.id === id ? { ...item, quantity } : item)));
    }

    remove(id: string): void {
        this.write(CartService.read().filter(item => item.id !== id));
    }

    // After an order is placed.
    clear(): void {
        localStorage.removeItem(CART_STORAGE_KEY);
        this.state.set([]);
    }

    private write(items: CartItem[]): void {
        localStorage.setItem(CART_STORAGE_KEY, JSON.stringify(items));
        this.state.set(items);
    }

    private static validate(quantity: number): void {
        if (!Number.isInteger(quantity) || quantity <= 0 || quantity > MAX_QUANTITY) {
            throw new RangeError(`Quantity must be between 1 and ${MAX_QUANTITY}.`);
        }
    }

    private static read(): CartItem[] {
        try {
            const items = JSON.parse(localStorage.getItem(CART_STORAGE_KEY) || '[]');
            return Array.isArray(items) ? items : [];
        } catch {
            return [];
        }
    }
}
