import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Title } from '@angular/platform-browser';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { BehaviorSubject } from 'rxjs';
import { ProductSummary } from '../catalog.models';
import { SearchComponent } from './search.component';

describe('SearchComponent', () => {
    let http: HttpTestingController;
    const boot: ProductSummary = { id: 'p1', friendlyUrl: 'red-boot', name: 'Red busbar boot', productImage: 'x.png', price: 10, available: 1 };

    function render(q?: string) {
        const params = new BehaviorSubject(convertToParamMap(q === undefined ? {} : { q }));
        TestBed.configureTestingModule({
            imports: [SearchComponent],
            providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([]), { provide: ActivatedRoute, useValue: { queryParamMap: params } }],
        });
        http = TestBed.inject(HttpTestingController);
        const fixture = TestBed.createComponent(SearchComponent);
        fixture.detectChanges();
        return { fixture, params, component: fixture.componentInstance };
    }
    const settle = async (fixture: { whenStable(): Promise<unknown>; detectChanges(): void }) => {
        await fixture.whenStable();
        fixture.detectChanges();
    };
    afterEach(() => http.verify());

    it('searches for the query and titles the results with it', async () => {
        const { fixture, component } = render(' busbar boot ');
        http.expectOne(r => r.url === '/api/products' && r.params.get('search') === 'busbar boot').flush([boot]);
        await settle(fixture);
        expect(component.results()?.name).toBe('1 result for “busbar boot”');
        expect(component.results()?.products).toEqual([boot]);
        expect(TestBed.inject(Title).getTitle()).toBe('Search');
    });

    it('says so when nothing matches', async () => {
        const { fixture, component } = render('anderson');
        http.expectOne(r => r.url === '/api/products').flush([]);
        await settle(fixture);
        expect(component.results()?.products).toEqual([]);
        expect((fixture.nativeElement as HTMLElement).textContent).toContain('No products match “anderson”');
    });

    it('does not search for nothing or a single character', async () => {
        const { fixture, params, component } = render();
        params.next(convertToParamMap({ q: 'b' }));
        await settle(fixture);
        http.expectNone(() => true);
        expect(component.results()).toBeNull();
    });

    it('shows an error when the search fails', async () => {
        const { fixture, component } = render('busbar');
        http.expectOne(r => r.url === '/api/products').flush(null, { status: 500, statusText: 'Server error' });
        await settle(fixture);
        expect(component.error()).toContain('Unable to search');
    });

    it('ignores an older search that finishes after a newer one', async () => {
        const { fixture, params, component } = render('busbar');
        const first = http.expectOne(r => r.params.get('search') === 'busbar');
        params.next(convertToParamMap({ q: 'fuse' }));
        http.expectOne(r => r.params.get('search') === 'fuse').flush([boot]);
        first.flush([]);
        await settle(fixture);
        expect(component.query()).toBe('fuse');
        expect(component.results()?.products).toEqual([boot]);
    });
});
