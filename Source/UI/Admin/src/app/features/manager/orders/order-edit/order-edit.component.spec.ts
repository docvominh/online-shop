import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { emptyAddress } from '@shop/shared';
import { OrderEditComponent, markPaidPolling } from './order-edit.component';
import { ManagedOrder, OrderStatus } from '../../manager.models';

describe('OrderEditComponent', () => {
    let http: HttpTestingController;
    let fixture: ComponentFixture<OrderEditComponent>;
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
        fixture = TestBed.createComponent(OrderEditComponent);
        http.expectOne('/api/manager/orders/1042').flush(order);
        await fixture.whenStable();
        return fixture.componentInstance;
    }
    // The address form loads the countries once it is shown.
    afterEach(() => {
        http.match('/api/countries').forEach(request => request.flush([]));
        http.verify();
    });

    describe('mark as paid', () => {
        const original = { ...markPaidPolling };
        beforeEach(() => Object.assign(markPaidPolling, { intervalMs: 0, attempts: 3 }));
        afterEach(() => Object.assign(markPaidPolling, original));

        // Answers each reload as it is made; the component waits between them.
        async function flushPolls(component: OrderEditComponent, ...orders: ManagedOrder[]) {
            for (const order of orders) {
                let requests = http.match('/api/manager/orders/1042');
                for (let tick = 0; requests.length === 0 && tick < 20; tick++) {
                    await new Promise(resolve => setTimeout(resolve));
                    requests = http.match('/api/manager/orders/1042');
                }
                expect(requests.length).withContext('reload made').toBe(1);
                requests[0].flush(order);
            }
            return component;
        }

        it('is offered only while the order awaits payment', async () => {
            const component = await render(managed('AwaitingPayment'));
            expect(component.canMarkPaid()).toBeTrue();
        });

        for (const status of ['Submitted', 'Paid', 'Shipped', 'Cancelled'] as const) {
            it(`is not offered for a ${status} order`, async () => {
                const component = await render(managed(status));
                expect(component.canMarkPaid()).toBeFalse();
            });
        }

        it('marks the order paid and waits for it to turn Paid', async () => {
            const component = await render(managed('AwaitingPayment'));
            component.confirmingPaid.set(true);

            const marking = component.markPaid();
            const request = http.expectOne('/api/manager/orders/1042/mark-paid');
            expect(request.request.method).toBe('POST');
            request.flush(managed('AwaitingPayment'));
            await flushPolls(component, managed('AwaitingPayment'), managed('Paid'));
            await marking;

            expect(component.order()?.status).toBe('Paid');
            expect(component.message()).toContain('Marked paid');
            expect(component.confirmingPaid()).toBeFalse();
            expect(component.canShip()).toBeTrue();
        });

        it('says to refresh when the order is not Paid yet after waiting', async () => {
            const component = await render(managed('AwaitingPayment'));

            const marking = component.markPaid();
            http.expectOne('/api/manager/orders/1042/mark-paid').flush(managed('AwaitingPayment'));
            await flushPolls(component, managed('AwaitingPayment'), managed('AwaitingPayment'), managed('AwaitingPayment'));
            await marking;

            expect(component.message()).toContain('Refresh the page in a moment');
        });

        it('stops waiting for Paid once the page is left', async () => {
            // Arrange
            const component = await render(managed('AwaitingPayment'));
            const marking = component.markPaid();
            http.expectOne('/api/manager/orders/1042/mark-paid').flush(managed('AwaitingPayment'));

            // Act
            fixture.destroy();
            await marking;
            await new Promise(resolve => setTimeout(resolve));

            // Assert
            expect(http.match('/api/manager/orders/1042').length).toBe(0);
            expect(component.message()).toBe('');
        });

        it('shows why the order could not be marked paid', async () => {
            const component = await render(managed('AwaitingPayment'));

            const marking = component.markPaid();
            http.expectOne('/api/manager/orders/1042/mark-paid').flush(
                { detail: 'Only an order awaiting payment can be marked paid.' },
                { status: 409, statusText: 'Conflict' },
            );
            await marking;

            expect(component.error()).toBe('Only an order awaiting payment can be marked paid.');
            expect(component.message()).toBe('');
        });
    });

    it('allows shipping a paid order and editing its address', async () => {
        const component = await render(managed('Paid'));
        expect(component.canShip()).toBeTrue();
        expect(component.canComplete()).toBeFalse();
        expect(component.addressLocked()).toBeFalse();
        expect(component.address()).toEqual(managed('Paid').customer);
    });

    it('does not allow shipping an order that is not paid', async () => {
        const component = await render(managed('AwaitingPayment'));
        expect(component.canShip()).toBeFalse();
    });

    it('ships with the trimmed tracking number and shows the updated order', async () => {
        const component = await render(managed('Paid'));
        component.trackingNumber.set(' 33ABC ');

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

    describe('tracking number box', () => {
        async function renderPaid() {
            const component = await render(managed('Paid'));
            fixture.detectChanges();
            await fixture.whenStable();
            const input = (fixture.nativeElement as HTMLElement).querySelector<HTMLInputElement>('#trackingNumber')!;
            input.value = ' 33abc ';
            input.dispatchEvent(new Event('input'));
            return { component, input };
        }
        async function refresh() {
            fixture.detectChanges();
            await fixture.whenStable();
        }

        it("shows the server's tracking number after shipping", async () => {
            // Arrange
            const { component, input } = await renderPaid();

            // Act
            const shipping = component.ship();
            http.expectOne('/api/manager/orders/1042/ship').flush(managed('Shipped', { trackingNumber: '33ABC', shippedOn: '2026-11-22T00:00:00Z' }));
            await shipping;
            await refresh();

            // Assert
            expect(input.value).toBe('33ABC');
        });

        it('keeps what the admin typed when shipping is refused', async () => {
            // Arrange
            const { component, input } = await renderPaid();

            // Act
            const shipping = component.ship();
            http.expectOne('/api/manager/orders/1042/ship').flush({ detail: 'Only a paid order can be shipped.' }, { status: 409, statusText: 'Conflict' });
            await shipping;
            await refresh();

            // Assert
            expect(component.trackingNumber()).toBe(' 33abc ');
            expect(input.value).toBe(' 33abc ');
        });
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
        component.trackingNumber.set('33ABC');

        const shipping = component.ship();
        http.expectOne('/api/manager/orders/1042/ship').flush({ detail: 'Only a paid order can be shipped.' }, { status: 409, statusText: 'Conflict' });
        await shipping;

        expect(component.error()).toBe('Only a paid order can be shipped.');
        expect(component.order()?.status).toBe('Paid');
    });

    it('saves the address and shows field errors from the server', async () => {
        const component = await render(managed('Paid'));
        component.address()!.postCode = 'abc';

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
