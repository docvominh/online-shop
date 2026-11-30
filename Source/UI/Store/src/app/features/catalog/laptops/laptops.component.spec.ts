import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ActivatedRoute, Params, Router, provideRouter } from '@angular/router';
import { BehaviorSubject } from 'rxjs';
import { LaptopPage, LaptopSummary } from '../catalog.models';
import { LaptopsComponent } from './laptops.component';
import { formatSize } from './laptop-format';

describe('LaptopsComponent', () => {
    let http: HttpTestingController;
    const air: LaptopSummary = {
        id: 'l1',
        friendlyUrl: 'macbook-air-m1-2020',
        name: 'MacBook Air (M1, 2020)',
        productImage: 'x.png',
        price: 999,
        available: 0,
        maker: 'Apple',
        productLine: 'MacBookAir',
        year: 2020,
        processor: 'Apple M1 (8-core)',
        processorMaker: 'Apple',
        screenInches: 13.3,
        weightKg: 1.29,
        ramMb: 8192,
        storageMb: 262144,
    };
    const result = (overrides: Partial<LaptopPage> = {}): LaptopPage => ({
        items: [air],
        total: 1,
        page: 1,
        pageSize: 24,
        facets: {
            makers: [
                { value: 'Apple', count: 1 },
                { value: 'Dell', count: 73 },
            ],
            lines: [
                { value: 'MacBookAir', count: 1 },
                { value: 'MacBookPro', count: 3 },
                { value: 'ThinkPad', count: 12 },
                { value: 'ZBook', count: 5 },
                { value: 'Rog', count: 7 },
                { value: 'Predator', count: 5 },
                { value: 'Raider', count: 4 },
                { value: 'GalaxyBookPro', count: 9 },
                { value: 'SurfaceLaptopGo', count: 2 },
                { value: 'Blade', count: 15 },
                { value: 'GigabyteGaming', count: 4 },
            ],
            chipMakers: [{ value: 'Apple', count: 1 }],
            architectures: [{ value: 'Arm64', count: 1 }],
            years: [{ value: '2020', count: 1 }],
            colors: [{ value: 'Gold', count: 1 }],
        },
        ...overrides,
    });

    function render(query: Params = {}) {
        const params = new BehaviorSubject<Params>(query);
        TestBed.configureTestingModule({
            imports: [LaptopsComponent],
            providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([]), { provide: ActivatedRoute, useValue: { queryParams: params } }],
        });
        http = TestBed.inject(HttpTestingController);
        const router = TestBed.inject(Router);
        const navigate = spyOn(router, 'navigate').and.resolveTo(true);
        const fixture = TestBed.createComponent(LaptopsComponent);
        fixture.detectChanges();
        return { fixture, params, navigate, component: fixture.componentInstance, element: fixture.nativeElement as HTMLElement };
    }
    const settle = async (fixture: { whenStable(): Promise<unknown>; detectChanges(): void }) => {
        await fixture.whenStable();
        fixture.detectChanges();
    };
    afterEach(() => http.verify());

    it('sends the page query to the Api and shows the laptops with their facet counts', async () => {
        const { fixture, element } = render({ lines: ['MacBookAir'], yearFrom: '2020' });
        const request = http.expectOne(r => r.url === '/api/products/laptops');
        expect(request.request.params.getAll('lines')).toEqual(['MacBookAir']);
        expect(request.request.params.get('yearFrom')).toBe('2020');
        request.flush(result());
        await settle(fixture);
        expect(element.textContent).toContain('MacBook Air (M1, 2020)');
        expect(element.textContent).toContain('MacBook Pro (3)');
        expect(element.textContent).toContain('Dell (73)');
        expect(element.textContent).toContain('ThinkPad (12)');
        expect(element.textContent).toContain('ZBook (5)');
        expect(element.textContent).toContain('ROG (7)');
        expect(element.textContent).toContain('Predator (5)');
        expect(element.textContent).toContain('Raider (4)');
        expect(element.textContent).toContain('Galaxy Book Pro (9)');
        expect(element.textContent).toContain('Surface Laptop Go (2)');
        expect(element.textContent).toContain('Blade (15)');
        expect(element.textContent).toContain('Gigabyte Gaming (4)');
        // The first checkboxes are the brands; then the lines, where MacBook Air is ticked.
        const ticked = Array.from(element.querySelectorAll<HTMLInputElement>('input[type=checkbox]')).filter(box => box.checked);
        expect(ticked.length).toBe(1);
        expect(ticked[0].parentElement!.textContent).toContain('MacBook Air');
    });

    it('adds and removes list filter values, starting again from page 1', async () => {
        const { fixture, component, navigate } = render({ lines: 'MacBookAir', page: '3' });
        http.expectOne(r => r.url === '/api/products/laptops').flush(result());
        await settle(fixture);

        component.toggle('lines', 'MacBookPro');
        expect(navigate.calls.mostRecent().args[1]!.queryParams).toEqual({ lines: ['MacBookAir', 'MacBookPro'], page: undefined });

        component.toggle('lines', 'MacBookAir');
        expect(navigate.calls.mostRecent().args[1]!.queryParams).toEqual({ lines: undefined, page: undefined });
    });

    it('filters by brand from the Brand facet', async () => {
        const { fixture, navigate, element } = render();
        http.expectOne(r => r.url === '/api/products/laptops').flush(result());
        await settle(fixture);

        const dell = Array.from(element.querySelectorAll('label.checkbox')).find(label => label.textContent!.includes('Dell (73)'))!;
        dell.querySelector('input')!.dispatchEvent(new Event('change'));

        expect(navigate.calls.mostRecent().args[1]!.queryParams).toEqual({ makers: ['Dell'], page: undefined });
    });

    it('leaves empty filters out of the URL', async () => {
        const { fixture, component, navigate } = render({ inStock: 'true' });
        http.expectOne(r => r.url === '/api/products/laptops').flush(result());
        await settle(fixture);

        component.set('inStock', false);

        expect(navigate.calls.mostRecent().args[1]!.queryParams).toEqual({ inStock: undefined, page: undefined });
    });

    it('pages through the results', async () => {
        const { fixture, component, navigate, element } = render();
        http.expectOne(r => r.url === '/api/products/laptops').flush(result({ total: 50 }));
        await settle(fixture);
        expect(component.pages()).toBe(3);
        expect(element.textContent).toContain('Page 1 of 3');

        element.querySelector<HTMLButtonElement>('.pagination-next')!.click();

        expect(navigate.calls.mostRecent().args[1]!.queryParams).toEqual({ page: 2 });
    });

    it('says so when nothing matches', async () => {
        const { fixture, element } = render({ weightMax: '0.5' });
        http.expectOne(r => r.url === '/api/products/laptops').flush(result({ items: [], total: 0 }));
        await settle(fixture);
        expect(element.textContent).toContain('No laptops match these filters');
        expect(element.querySelector('.pagination')).toBeNull();
    });

    it('shows an error when the Api fails', async () => {
        const { fixture, component } = render();
        http.expectOne(r => r.url === '/api/products/laptops').flush(null, { status: 500, statusText: 'Server error' });
        await settle(fixture);
        expect(component.error()).toContain('Unable to load laptops');
    });
});

// Outside LaptopsComponent: that suite's afterEach verifies an HttpTestingController this test never creates.
describe('formatSize', () => {
    it('formats sizes from MB', () => {
        expect(formatSize(1)).toBe('1 MB');
        expect(formatSize(1300)).toBe('1.3 GB');
        expect(formatSize(24576)).toBe('24 GB');
        expect(formatSize(8388608)).toBe('8 TB');
    });
});
