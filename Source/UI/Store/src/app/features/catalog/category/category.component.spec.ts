import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Title } from '@angular/platform-browser';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { BehaviorSubject } from 'rxjs';
import { ProductSummary } from '../catalog.models';
import { CategoryComponent } from './category.component';

describe('CategoryComponent', () => {
    let http: HttpTestingController;
    const fuse: ProductSummary = { id: 'p1', friendlyUrl: 'fuse', name: 'Fuse', productImage: 'x.png', price: 10, available: 1 };
    const byTag = (tag: string) => (request: { url: string; params: { get(name: string): string | null } }) =>
        request.url === '/api/products' && request.params.get('tag') === tag;

    function render() {
        const params = new BehaviorSubject(convertToParamMap({ slug: 'fuse-box' }));
        TestBed.configureTestingModule({
            imports: [CategoryComponent],
            providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([]), { provide: ActivatedRoute, useValue: { paramMap: params } }],
        });
        http = TestBed.inject(HttpTestingController);
        const fixture = TestBed.createComponent(CategoryComponent);
        fixture.detectChanges();
        return { fixture, params, element: fixture.nativeElement as HTMLElement };
    }
    const settle = async (fixture: { whenStable(): Promise<unknown>; detectChanges(): void }) => {
        await fixture.whenStable();
        fixture.detectChanges();
    };
    afterEach(() => http.verify());

    it('shows the category name and the products with its tag', async () => {
        const { fixture, element } = render();
        http.expectOne(byTag('fuse-box')).flush([fuse]);
        await settle(fixture);
        expect(element.querySelector('h1')?.textContent).toBe('Fuse box');
        expect(element.querySelectorAll('app-product-card').length).toBe(1);
        expect(TestBed.inject(Title).getTitle()).toBe('Fuse box');
    });

    it('reloads when switching category and ignores the slower earlier response', async () => {
        const { fixture, params, element } = render();
        const first = http.expectOne(byTag('fuse-box'));
        params.next(convertToParamMap({ slug: 'tool' }));
        http.expectOne(byTag('tool')).flush([]);
        first.flush([fuse]);
        await settle(fixture);
        expect(element.querySelector('h1')?.textContent).toBe('Tool');
        expect(element.textContent).toContain('No products in this category yet.');
    });

    it('names a category that is not in the menu after its tag', async () => {
        const { fixture, params, element } = render();
        http.expectOne(byTag('fuse-box')).flush([]);
        params.next(convertToParamMap({ slug: 'cable' }));
        http.expectOne(byTag('cable')).flush([fuse]);
        await settle(fixture);
        expect(element.querySelector('h1')?.textContent).toBe('cable');
    });

    it('shows an error when the products cannot be loaded', async () => {
        const { fixture, element } = render();
        http.expectOne(byTag('fuse-box')).flush(null, { status: 500, statusText: 'Server error' });
        await settle(fixture);
        expect(element.querySelector('[role="alert"]')?.textContent).toContain('Unable to load products.');
    });
});
