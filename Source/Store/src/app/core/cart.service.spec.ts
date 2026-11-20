import { TestBed } from '@angular/core/testing';
import { CART_STORAGE_KEY, CartService } from './cart.service';

describe('CartService', () => {
    afterEach(() => localStorage.removeItem(CART_STORAGE_KEY));
    const create = () => TestBed.inject(CartService);
    const stored = () => JSON.parse(localStorage.getItem(CART_STORAGE_KEY)!);

    it('adds a new item and stores it', () => {
        const cart = create();
        cart.add('p3', 2);
        expect(cart.count()).toBe(1);
        expect(stored()).toEqual([{ id: 'p3', quantity: 2 }]);
    });

    it('increases the quantity of an existing item', () => {
        localStorage.setItem(CART_STORAGE_KEY, JSON.stringify([{ id: 'p3', quantity: 2 }]));
        const cart = create();
        cart.add('p3', 5);
        expect(cart.count()).toBe(1);
        expect(stored()).toEqual([{ id: 'p3', quantity: 7 }]);
    });

    it('treats an empty stored cart as empty', () => {
        localStorage.setItem(CART_STORAGE_KEY, '');
        expect(create().count()).toBe(0);
    });

    it('recovers from corrupt storage', () => {
        localStorage.setItem(CART_STORAGE_KEY, '{oops');
        const cart = create();
        expect(cart.count()).toBe(0);
        cart.add('p1', 1);
        expect(stored()).toEqual([{ id: 'p1', quantity: 1 }]);
    });

    it('rejects a zero, negative or fractional quantity', () => {
        const cart = create();
        for (const quantity of [0, -1, 1.5]) expect(() => cart.add('p1', quantity)).toThrowError(RangeError);
        expect(localStorage.getItem(CART_STORAGE_KEY)).toBeNull();
    });

    it('picks up changes made in another tab', () => {
        const cart = create();
        localStorage.setItem(
            CART_STORAGE_KEY,
            JSON.stringify([
                { id: 'p1', quantity: 1 },
                { id: 'p2', quantity: 1 },
            ]),
        );
        window.dispatchEvent(new StorageEvent('storage', { key: CART_STORAGE_KEY }));
        expect(cart.count()).toBe(2);
    });

    it('caps a merged quantity at the maximum', () => {
        const cart = create();
        cart.add('p1', 900);
        cart.add('p1', 900);
        expect(stored()).toEqual([{ id: 'p1', quantity: 1000 }]);
    });

    it('sets the quantity of one item', () => {
        localStorage.setItem(
            CART_STORAGE_KEY,
            JSON.stringify([
                { id: 'p1', quantity: 1 },
                { id: 'p2', quantity: 1 },
            ]),
        );
        const cart = create();
        cart.setQuantity('p2', 9);
        expect(stored()).toEqual([
            { id: 'p1', quantity: 1 },
            { id: 'p2', quantity: 9 },
        ]);
    });

    it('rejects an out of range quantity', () => {
        const cart = create();
        expect(() => cart.setQuantity('p1', 0)).toThrowError(RangeError);
        expect(() => cart.setQuantity('p1', 1001)).toThrowError(RangeError);
    });

    it('removes one item and keeps the rest of storage', () => {
        localStorage.setItem('other-key', 'kept');
        localStorage.setItem(
            CART_STORAGE_KEY,
            JSON.stringify([
                { id: 'p1', quantity: 1 },
                { id: 'p2', quantity: 1 },
            ]),
        );
        const cart = create();
        cart.remove('p1');
        expect(cart.count()).toBe(1);
        expect(stored()).toEqual([{ id: 'p2', quantity: 1 }]);
        expect(localStorage.getItem('other-key')).toBe('kept');
        localStorage.removeItem('other-key');
    });

    it('clears the cart', () => {
        localStorage.setItem(CART_STORAGE_KEY, JSON.stringify([{ id: 'p1', quantity: 1 }]));
        const cart = create();
        cart.clear();
        expect(cart.count()).toBe(0);
        expect(localStorage.getItem(CART_STORAGE_KEY)).toBeNull();
    });
});
