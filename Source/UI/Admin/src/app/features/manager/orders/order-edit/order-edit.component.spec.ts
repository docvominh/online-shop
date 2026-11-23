import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { emptyAddress } from '@shop/shared';
import { OrderEditComponent } from './order-edit.component';
import { ManagedOrder, OrderStatus } from '../../manager.models';

describe('OrderEditComponent', () => {
    let http: HttpTestingController;
    const managed = (status: OrderStatus, changes: Partial<ManagedOrder> = {}): ManagedOrder => ({
        orderNumber: 1042,
        orderId: 'o1',
        createdOn: '2026-11-21T00:00:00Z',
        status,
        failureReason: null,
        trackingNumber: null,
        shippedOn: null,
        completedOn: null,
        customer: { ...emptyAddress(), firstName: 'Ann', postCode: '3034' },
        items: [],
        subtotal: 10,
        gstTax: 1,
        shippingFee: 14,
        total: 25,
        ...changes,
    });

    async function render(order: ManagedOrder) {
        TestBed.configureTestingModule({
            imports: [OrderEditComponent],
            providers: [
                provideHttpClient(),
                provideHttpClientTesting(),
                provideRouter([]),
                { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({ orderNumber: '1042' }) } } },
            ],
        });
        http = TestBed.inject(HttpTestingController);
        const fixture = TestBed.createComponent(OrderEditComponent);
        http.expectOne('/api/manager/orders/1042').flush(order);
        await fixture.whenStable();
        return fixture.componentInstance;
    }
    // The address form loads the countries once it is shown.
    afterEach(() => {
        http.match('/api/countries').forEach(request => request.flush([]));
        http.verify();
    });

    it('allows shipping a paid order and editing its address', async () => {
        const component = await render(managed('Paid'));
        expect(component.canShip()).toBeTrue();
        expect(component.canComplete()).toBeFalse();
        expect(component.addressLocked()).toBeFalse();
        expect(component.address).toEqual(managed('Paid').customer);
    });

    it('does not allow shipping an order that is not paid', async () => {
        const component = await render(managed('AwaitingPayment'));
        expect(component.canShip()).toBeFalse();
    });

    it('ships with the trimmed tracking number and shows the updated order', async () => {
        const component = await render(managed('Paid'));
        component.trackingNumber = ' 33ABC ';

        const shipping = component.ship();
        const request = http.expectOne('/api/manager/orders/1042/ship');
        expect(request.request.body).toEqual({ trackingNumber: '33ABC' });
        request.flush(managed('Shipped', { trackingNumber: '33ABC', shippedOn: '2026-11-22T00:00:00Z' }));
        await shipping;

        expect(component.order()?.status).toBe('Shipped');
        expect(component.message()).toContain('The customer has been emailed');
        expect(component.canComplete()).toBeTrue();
        expect(component.addressLocked()).toBeTrue();
    });

    it('marks a shipped order done', async () => {
        const component = await render(managed('Shipped', { trackingNumber: '33ABC', shippedOn: '2026-11-22T00:00:00Z' }));

        const completing = component.complete();
        http.expectOne('/api/manager/orders/1042/complete').flush(managed('Done', { completedOn: '2026-11-23T00:00:00Z' }));
        await completing;

        expect(component.order()?.status).toBe('Done');
        expect(component.canShip()).toBeFalse();
    });

    it('shows the reason when the status does not allow the change', async () => {
        const component = await render(managed('Paid'));
        component.trackingNumber = '33ABC';

        const shipping = component.ship();
        http.expectOne('/api/manager/orders/1042/ship').flush({ detail: 'Only a paid order can be shipped.' }, { status: 409, statusText: 'Conflict' });
        await shipping;

        expect(component.error()).toBe('Only a paid order can be shipped.');
        expect(component.order()?.status).toBe('Paid');
    });

    it('saves the address and shows field errors from the server', async () => {
        const component = await render(managed('Paid'));
        component.address!.postCode = 'abc';

        const saving = component.saveAddress();
        const request = http.expectOne('/api/manager/orders/1042/address');
        expect(request.request.body.postCode).toBe('abc');
        request.flush({ errors: { PostCode: ['PostCode is not valid for the selected country'] } }, { status: 400, statusText: 'Bad Request' });
        await saving;

        expect(component.fieldErrors()).toEqual({ postCode: 'PostCode is not valid for the selected country' });
        expect(component.order()?.customer.postCode).toBe('3034');
    });

    it('says when the order does not exist', async () => {
        TestBed.configureTestingModule({
            imports: [OrderEditComponent],
            providers: [
                provideHttpClient(),
                provideHttpClientTesting(),
                provideRouter([]),
                { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({ orderNumber: '7' }) } } },
            ],
        });
        http = TestBed.inject(HttpTestingController);
        const fixture = TestBed.createComponent(OrderEditComponent);
        http.expectOne('/api/manager/orders/7').flush(null, { status: 404, statusText: 'Not Found' });
        await fixture.whenStable();

        expect(fixture.componentInstance.error()).toBe('Order 7 not found.');
    });
});
