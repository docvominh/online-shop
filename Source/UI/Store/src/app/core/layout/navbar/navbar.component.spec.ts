import { computed, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { AuthService, JwtClaims } from '@shop/shared';
import { NavbarComponent } from './navbar.component';
import { environment } from '../../../../environments/environment';

describe('NavbarComponent', () => {
    afterEach(() => localStorage.removeItem('current-cart'));

    function render(user: JwtClaims | null = null) {
        const current = signal(user);
        const auth = { user: current, isAuthenticated: computed(() => current() !== null), logout: jasmine.createSpy('logout').and.resolveTo() };
        TestBed.configureTestingModule({
            imports: [NavbarComponent],
            providers: [provideRouter([{ path: '**', children: [] }]), { provide: AuthService, useValue: auth }],
        });
        const fixture = TestBed.createComponent(NavbarComponent);
        fixture.detectChanges();
        const element = fixture.nativeElement as HTMLElement;
        const links = () => Array.from(element.querySelectorAll('a')).map(a => a.textContent!.trim());
        return { fixture, element, links, auth };
    }

    it('shows the product categories and a login link for guests', () => {
        const { element, links } = render();
        expect(links()).toContain('Fuse box');
        expect(element.querySelector('a[href="/category/fuse-box"]')).not.toBeNull();
        expect(element.querySelector('a[href^="/login?returnUrl="]')).not.toBeNull();
        expect(links()).not.toContain('Log out');
    });

    it('shows the user name and account links when signed in', () => {
        const { links } = render({ name: 'Minh Pham', roles: [] });
        expect(links()).toContain('Minh Pham');
        expect(links()).toContain('Log out');
        expect(links()).not.toContain('Manager');
        expect(links()).not.toContain('Login');
    });

    it('shows admins a link to the Admin app', () => {
        const { element, links } = render({ email: 'admin@test.com', roles: ['Admin'] });
        expect(links()).toContain('Manager');
        expect(element.querySelector(`a[href="${environment.adminUrl}"]`)).not.toBeNull();
    });

    it('does not return to one-time pages after login', async () => {
        const { fixture, element } = render();
        await TestBed.inject(Router).navigateByUrl('/confirm-email?userId=u&code=c');
        fixture.detectChanges();
        expect(element.querySelector('a[href="/login?returnUrl=%2F"]')).not.toBeNull();
    });

    it('shows the cart count from storage', () => {
        localStorage.setItem('current-cart', JSON.stringify([{ id: 'p1' }, { id: 'p2' }]));
        expect(render().element.querySelector('.cart-count')?.textContent?.trim()).toBe('2');
    });

    it('hides the cart count when storage is empty or corrupt', () => {
        localStorage.setItem('current-cart', '{not json');
        expect(render().element.querySelector('.cart-count')).toBeNull();
    });

    it('logs out and returns home', async () => {
        const { fixture, auth } = render({ name: 'Minh', roles: [] });
        const navigate = spyOn(TestBed.inject(Router), 'navigateByUrl').and.resolveTo(true);
        await fixture.componentInstance.logout();
        expect(auth.logout).toHaveBeenCalled();
        expect(navigate).toHaveBeenCalledWith('/');
    });

    it('opens the search page for the typed text, and ignores a blank search', () => {
        const { fixture } = render();
        const navigate = spyOn(TestBed.inject(Router), 'navigate').and.resolveTo(true);
        const input = document.createElement('input');
        const event = new Event('submit', { cancelable: true });

        input.value = '  busbar boot ';
        fixture.componentInstance.search(event, input);
        expect(event.defaultPrevented).toBeTrue();
        expect(navigate).toHaveBeenCalledOnceWith(['/search'], { queryParams: { q: 'busbar boot' } });

        input.value = '   ';
        fixture.componentInstance.search(new Event('submit', { cancelable: true }), input);
        expect(navigate).toHaveBeenCalledTimes(1);
    });

    it('no longer has a Contact menu link', () => {
        expect(render().element.querySelector('a[href="/contact"]')).toBeNull();
    });

    it('opens the phone search box from the icon, and closes it again', () => {
        const { fixture, element } = render();
        fixture.componentInstance.toggleSearch();
        fixture.detectChanges();
        expect(element.querySelector('.mobile-search input')).not.toBeNull();

        fixture.componentInstance.closeMenus();
        fixture.detectChanges();
        expect(element.querySelector('.mobile-search')).toBeNull();
    });

    it('keeps the search text in the box on the results page only', () => {
        const { fixture } = render();
        fixture.componentInstance.url.set('/search?q=busbar%20boot');
        expect(fixture.componentInstance.searchText()).toBe('busbar boot');
        fixture.componentInstance.url.set('/product/busbar?q=x');
        expect(fixture.componentInstance.searchText()).toBe('');
    });

    it('lets keyboard users open the user menu and log out', () => {
        // Arrange
        const { fixture, element, auth } = render({ name: 'Minh Pham', roles: [] });
        const userMenu = Array.from(element.querySelectorAll<HTMLElement>('a[role="button"]')).find(a => a.textContent!.trim() === 'Minh Pham')!;
        const enter = () => new KeyboardEvent('keydown', { key: 'Enter', cancelable: true });

        // Act
        userMenu.dispatchEvent(enter());
        fixture.detectChanges();
        const logout = Array.from(element.querySelectorAll<HTMLElement>('a[role="button"]')).find(a => a.textContent!.trim() === 'Log out')!;
        logout.dispatchEvent(enter());

        // Assert
        expect(userMenu.tabIndex).toBe(0);
        expect(userMenu.getAttribute('aria-expanded')).toBe('true');
        expect(logout.tabIndex).toBe(0);
        expect(auth.logout).toHaveBeenCalledTimes(1);
    });

    it('reports a closed product menu to screen readers', () => {
        // Arrange
        const { element } = render();

        // Act
        const product = Array.from(element.querySelectorAll<HTMLElement>('a[role="button"]')).find(a => a.textContent!.trim() === 'Product');

        // Assert
        expect(product?.getAttribute('aria-expanded')).toBe('false');
    });
});
