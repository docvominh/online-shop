import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { NavbarComponent } from './navbar.component';

describe('NavbarComponent', () => {
    afterEach(() => localStorage.removeItem('current-cart'));

    function render() {
        TestBed.configureTestingModule({
            imports: [NavbarComponent],
            providers: [provideRouter([{ path: '**', children: [] }])],
        });
        const fixture = TestBed.createComponent(NavbarComponent);
        fixture.detectChanges();
        const element = fixture.nativeElement as HTMLElement;
        const links = () => Array.from(element.querySelectorAll('a')).map(a => a.textContent!.trim());
        return { fixture, element, links };
    }

    it('shows the product categories, and no login until the store has one', () => {
        const { element, links } = render();
        expect(links()).toContain('Fuse box');
        expect(element.querySelector('a[href="/category/fuse-box"]')).not.toBeNull();
        expect(element.querySelector('a[href^="/login"]')).toBeNull();
        expect(links()).not.toContain('Manager');
    });

    it('shows the cart count from storage', () => {
        localStorage.setItem('current-cart', JSON.stringify([{ id: 'p1' }, { id: 'p2' }]));
        expect(render().element.querySelector('.cart-count')?.textContent?.trim()).toBe('2');
    });

    it('hides the cart count when storage is empty or corrupt', () => {
        localStorage.setItem('current-cart', '{not json');
        expect(render().element.querySelector('.cart-count')).toBeNull();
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
});
