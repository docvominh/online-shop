import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { CatalogService } from './catalog.service';

describe('CatalogService', () => {
    let http: HttpTestingController;
    let service: CatalogService;

    beforeEach(() => {
        TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
        http = TestBed.inject(HttpTestingController);
        service = TestBed.inject(CatalogService);
    });
    afterEach(() => http.verify());

    it('lists products without a filter', async () => {
        const products = service.products();
        const request = http.expectOne('/api/products');
        expect(request.request.params.keys()).toEqual([]);
        request.flush([]);
        expect(await products).toEqual([]);
    });

    it('filters products by tag or search text', async () => {
        const byTag = service.products({ tag: 'fuse-box' });
        http.expectOne('/api/products?tag=fuse-box').flush([]);
        await byTag;

        const bySearch = service.products({ search: 'cable 10m' });
        http.expectOne(request => request.url === '/api/products' && request.params.get('search') === 'cable 10m').flush([]);
        await bySearch;
    });

    it('loads a product by its friendly URL, encoded', async () => {
        const product = service.product('a/b');
        http.expectOne('/api/products/a%2Fb').flush({ name: 'A' });
        expect((await product).name).toBe('A');
    });

    it('rejects when the product is not found', async () => {
        const product = service.product('missing');
        http.expectOne('/api/products/missing').flush(null, { status: 404, statusText: 'Not Found' });
        await expectAsync(product).toBeRejected();
    });
});
