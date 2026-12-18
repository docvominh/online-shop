import { Route } from '@angular/router';
import managerRoutes from './manager.routes';

describe('manager routes', () => {
    const pages = (): Route[] => managerRoutes[0].children!;

    it('gives every manager page a browser tab title', () => {
        // Arrange
        const routed = pages().filter(route => route.component);

        // Act
        const untitled = routed.filter(route => !route.title).map(route => route.path);

        // Assert
        expect(routed.length).toBeGreaterThan(0);
        expect(untitled).toEqual([]);
    });

    it('tells a new product apart from an edited one', () => {
        // Arrange
        const title = (path: string) => pages().find(route => route.path === path)?.title;

        // Act
        const titles = [title('products/new'), title('products/:id')];

        // Assert
        expect(titles).toEqual(['New product', 'Edit product']);
    });

    it('leaves the default redirect without a title', () => {
        // Arrange
        const redirect = pages().find(route => route.path === '');

        // Act
        const title = redirect?.title;

        // Assert
        expect(redirect?.redirectTo).toBe('orders');
        expect(title).toBeUndefined();
    });
});
