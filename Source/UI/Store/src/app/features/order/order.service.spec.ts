import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { OrderService } from './order.service';
import { emptyAddress } from './address-form/address-form.component';

describe('OrderService', () => {
    let http: HttpTestingController;
    let service: OrderService;

    beforeEach(() => {
        TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
        http = TestBed.inject(HttpTestingController);
        service = TestBed.inject(OrderService);
    });
    afterEach(() => http.verify());

    it('quotes the cart as productId and quantity', async () => {
        const quote = service.quote([{ id: 'p1', quantity: 2 }]);
        const request = http.expectOne('/api/orders/quote');
        expect(request.request.method).toBe('POST');
        expect(request.request.body).toEqual({ items: [{ productId: 'p1', quantity: 2 }] });
        request.flush({ items: [], subtotal: 0, gstTax: 0, shippingFee: 0, total: 0 });
        expect((await quote).total).toBe(0);
    });

    it('checks out with items and customer, returning the order id', async () => {
        const customer = emptyAddress();
        const orderId = service.checkout([{ id: 'p1', quantity: 1 }], customer);
        const request = http.expectOne('/api/orders');
        expect(request.request.body).toEqual({ items: [{ productId: 'p1', quantity: 1 }], customer });
        request.flush({ orderId: 'o1' }, { status: 202, statusText: 'Accepted' });
        expect(await orderId).toBe('o1');
    });

    it('rejects a checkout the server refuses', async () => {
        const orderId = service.checkout([{ id: 'p1', quantity: 1 }], emptyAddress());
        http.expectOne('/api/orders').flush({ errors: { 'Customer.FirstName': ['FirstName is required'] } }, { status: 400, statusText: 'Bad Request' });
        await expectAsync(orderId).toBeRejected();
    });

    it('loads an order by id, and the countries', async () => {
        const order = service.order('o1');
        http.expectOne('/api/orders/o1').flush({ orderId: 'o1' });
        expect((await order).orderId).toBe('o1');

        const countries = service.countries();
        http.expectOne('/api/countries').flush([{ code: 'AU' }]);
        expect((await countries)[0].code).toBe('AU');
    });
});
