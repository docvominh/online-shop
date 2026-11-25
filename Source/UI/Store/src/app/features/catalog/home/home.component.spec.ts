import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { HomeComponent } from './home.component';
import { ProductSummary } from '../catalog.models';
import { CATEGORIES } from '../../../shared/categories';

describe('HomeComponent', () => {
    let http: HttpTestingController;

    function render() {
        TestBed.configureTestingModule({ imports: [HomeComponent], providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
        http = TestBed.inject(HttpTestingController);
        const fixture = TestBed.createComponent(HomeComponent);
        fixture.detectChanges();
        return fixture;
    }
    afterEach(() => http.verify());

    const products: ProductSummary[] = [
        { id: 'p1', friendlyUrl: 'fuse', name: 'Fuse', productImage: 'x.png', price: 10, available: 1 },
        { id: 'p2', friendlyUrl: 'misc', name: 'Misc', productImage: 'y.png', price: 5, available: 1 },
    ];

    it('shows the newest products', async () => {
        const fixture = render();
        http.expectOne('/api/products').flush(products);
        await fixture.whenStable();
        fixture.detectChanges();
        const element: HTMLElement = fixture.nativeElement;
        expect(element.querySelector('.home-title .title')?.textContent?.trim()).toBe('New products');
        expect(element.querySelectorAll('app-product-card').length).toBe(2);
    });

    it('links every menu category', async () => {
        const fixture = render();
        http.expectOne('/api/products').flush([]);
        await fixture.whenStable();
        fixture.detectChanges();
        const element: HTMLElement = fixture.nativeElement;
        expect(Array.from(element.querySelectorAll('#shop-by-category + .tags a')).map(a => a.getAttribute('href'))).toEqual(
            CATEGORIES.map(category => `/category/${category.slug}`),
        );
    });

    it('shows an error and retries', async () => {
        const fixture = render();
        http.expectOne('/api/products').flush(null, { status: 500, statusText: 'Server error' });
        await fixture.whenStable();
        fixture.detectChanges();
        const element: HTMLElement = fixture.nativeElement;
        expect(element.querySelector('[role="alert"]')?.textContent).toContain('Unable to load products');

        element.querySelector<HTMLButtonElement>('[role="alert"] button')!.click();
        http.expectOne('/api/products').flush(products);
        await fixture.whenStable();
        fixture.detectChanges();
        expect(element.querySelector('[role="alert"]')).toBeNull();
        expect(element.querySelectorAll('app-product-card').length).toBe(2);
    });
});
