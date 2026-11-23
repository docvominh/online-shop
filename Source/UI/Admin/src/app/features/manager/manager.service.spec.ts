import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ManagerService } from './manager.service';
import { SaveProductRequest } from './manager.models';
import { emptyAddress } from '@shop/shared';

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

    it('lists stock and sets the units on hand of one product', async () => {
        const stock = service.stock();
        http.expectOne('/api/manager/stock').flush([{ productId: 'p7', onHand: 5, reserved: 1, available: 4 }]);
        expect((await stock)[0].available).toBe(4);

        const saved = service.setStock('p7', 9);
        const request = http.expectOne('/api/manager/stock/p7');
        expect(request.request.method).toBe('PUT');
        expect(request.request.body).toEqual({ onHand: 9 });
        request.flush({ productId: 'p7', onHand: 9, reserved: 1, available: 8 });
        expect((await saved).onHand).toBe(9);
    });

    it('searches orders and loads one by number', async () => {
        const orders = service.orders('ann');
        const search = http.expectOne(request => request.url === '/api/manager/orders');
        expect(search.request.params.get('search')).toBe('ann');
        search.flush([]);
        expect(await orders).toEqual([]);

        const order = service.order(1042);
        http.expectOne('/api/manager/orders/1042').flush({ orderNumber: 1042 });
        expect((await order).orderNumber).toBe(1042);
    });

    it('changes the address, ships, completes and deletes an order', async () => {
        const address = service.changeAddress(1042, { ...emptyAddress(), firstName: 'Ann' });
        const put = http.expectOne('/api/manager/orders/1042/address');
        expect(put.request.method).toBe('PUT');
        expect(put.request.body.firstName).toBe('Ann');
        put.flush({ orderNumber: 1042 });
        await address;

        const shipped = service.shipOrder(1042, '33ABC');
        const ship = http.expectOne('/api/manager/orders/1042/ship');
        expect(ship.request.method).toBe('POST');
        expect(ship.request.body).toEqual({ trackingNumber: '33ABC' });
        ship.flush({ status: 'Shipped' });
        expect((await shipped).status).toBe('Shipped');

        const completed = service.completeOrder(1042);
        const complete = http.expectOne('/api/manager/orders/1042/complete');
        expect(complete.request.method).toBe('POST');
        complete.flush({ status: 'Done' });
        expect((await completed).status).toBe('Done');

        const deleted = service.deleteOrder(1042);
        const remove = http.expectOne('/api/manager/orders/1042');
        expect(remove.request.method).toBe('DELETE');
        remove.flush(null);
        await deleted;
    });

    it('loads the revenue of a year', async () => {
        const revenue = service.revenue(2026);
        const request = http.expectOne(r => r.url === '/api/manager/revenue');
        expect(request.request.params.get('year')).toBe('2026');
        request.flush([1, 2]);
        expect(await revenue).toEqual([1, 2]);
    });

    it('lists, uploads and deletes product files', async () => {
        const listed = service.files('p7');
        const list = http.expectOne(request => request.url === '/api/manager/files');
        expect(list.request.params.get('productId')).toBe('p7');
        list.flush([]);
        expect(await listed).toEqual([]);

        const file = new File(['x'], 'fuse.png', { type: 'image/png' });
        const uploaded = service.uploadFiles('p7', [file]);
        const upload = http.expectOne('/api/manager/files');
        expect(upload.request.method).toBe('POST');
        const form = upload.request.body as FormData;
        expect(form.get('productId')).toBe('p7');
        expect(form.getAll('files')).toEqual([file]);
        upload.flush([{ id: 'f1' }]);
        expect((await uploaded)[0].id).toBe('f1');

        const unlinked = service.uploadFiles(null, [file]);
        const create = http.expectOne('/api/manager/files');
        expect((create.request.body as FormData).has('productId')).toBeFalse();
        create.flush([]);
        await unlinked;

        const deleted = service.deleteFile('f1');
        const remove = http.expectOne('/api/manager/files/f1');
        expect(remove.request.method).toBe('DELETE');
        remove.flush(null);
        await deleted;
    });
});
