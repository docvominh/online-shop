import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ManagerService } from './manager.service';
import { SaveProductRequest } from './manager.models';

describe('ManagerService', () => {
    let http: HttpTestingController;
    let service: ManagerService;
    const product: SaveProductRequest = {
        name: 'Busbar',
        friendlyUrl: 'busbar',
        productImage: 'https://img/busbar.png',
        productSize: 'Large',
        price: 120,
        publish: true,
        selectedTagIds: ['t1'],
    };

    beforeEach(() => {
        TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
        http = TestBed.inject(HttpTestingController);
        service = TestBed.inject(ManagerService);
    });
    afterEach(() => http.verify());

    it('lists products and loads one', async () => {
        const products = service.products();
        http.expectOne('/api/manager/products').flush([]);
        expect(await products).toEqual([]);

        const loaded = service.product('p7');
        http.expectOne('/api/manager/products/p7').flush({ id: 'p7' });
        expect((await loaded).id).toBe('p7');
    });

    it('creates a new product with POST and updates an existing one with PUT', async () => {
        const created = service.saveProduct(null, product);
        const create = http.expectOne('/api/manager/products');
        expect(create.request.method).toBe('POST');
        expect(create.request.body).toEqual(product);
        create.flush({});
        await created;

        const updated = service.saveProduct('p7', product);
        const update = http.expectOne('/api/manager/products/p7');
        expect(update.request.method).toBe('PUT');
        update.flush({});
        await updated;
    });

    it('saves a tag with POST or PUT', async () => {
        const created = service.saveTag(null, { name: 'Battery' });
        const create = http.expectOne(request => request.method === 'POST' && request.url === '/api/manager/tags');
        expect(create.request.body).toEqual({ name: 'Battery' });
        create.flush(null);
        await created;

        const updated = service.saveTag('t3', { name: 'Battery' });
        const update = http.expectOne(request => request.method === 'PUT' && request.url === '/api/manager/tags/t3');
        expect(update.request.body).toEqual({ name: 'Battery' });
        update.flush(null);
        await updated;
    });

    it('rejects when the Api fails, e.g. without an Admin token', async () => {
        const products = service.products();
        http.expectOne('/api/manager/products').flush(null, { status: 401, statusText: 'Unauthorized' });
        await expectAsync(products).toBeRejected();
    });
});
