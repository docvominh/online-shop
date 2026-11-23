import { TestBed, fakeAsync, flushMicrotasks, tick } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ActivatedRoute, Router, convertToParamMap, provideRouter } from '@angular/router';
import { OrderDetail, OrderStatus } from '../order.models';
import { MAX_POLLS, OrderDetailComponent, POLL_INTERVAL_MS, browser } from './order-detail.component';

describe('OrderDetailComponent', () => {
    let http: HttpTestingController;
    let assign: jasmine.Spy;

    const order = (status: OrderStatus, paymentUrl: string | null = null): OrderDetail => ({
        orderId: 'o1',
        orderNumber: 1042,
        status,
        trackingNumber: status === 'Shipped' || status === 'Done' ? '33ABC' : null,
        paymentUrl,
        failureReason: status === 'Rejected' ? 'Not enough stock.' : null,
        createdOn: '2026-11-21T00:00:00Z',
        customer: { name: 'Ann Lee', phone: '+61 481', email: 'a@shop.test', shippingAddress: '1 Main St' },
        items: [],
        subtotal: 10,
        gstTax: 1,
        shippingFee: 14,
        total: 25,
    });

    function create(query: Record<string, string> = {}) {
        TestBed.configureTestingModule({
            imports: [OrderDetailComponent],
            providers: [
                provideHttpClient(),
                provideHttpClientTesting(),
                provideRouter([]),
                {
                    provide: ActivatedRoute,
                    useValue: { snapshot: { paramMap: convertToParamMap({ orderId: 'o1' }), queryParamMap: convertToParamMap(query) } },
                },
            ],
        });
        http = TestBed.inject(HttpTestingController);
        assign = spyOn(browser, 'assign');
        const navigate = spyOn(TestBed.inject(Router), 'navigate').and.resolveTo(true);
        const component = TestBed.createComponent(OrderDetailComponent).componentInstance;
        return { component, navigate };
    }

    function respond(detail: OrderDetail) {
        http.expectOne('/api/orders/o1').flush(detail);
        flushMicrotasks();
    }

    afterEach(() => http.verify());

    it('polls until the payment page is ready, then goes to Stripe after checkout', fakeAsync(() => {
        const { component, navigate } = create({ pay: '1' });
        expect(navigate).toHaveBeenCalledWith([], jasmine.objectContaining({ queryParams: { pay: null }, replaceUrl: true }));

        respond(order('Submitted'));
        expect(component.polling()).toBeTrue();
        tick(POLL_INTERVAL_MS);
        respond(order('AwaitingPayment', 'https://stripe/pay'));

        expect(assign).toHaveBeenCalledWith('https://stripe/pay');
        expect(component.polling()).toBeFalse();
    }));

    it('shows the pay button instead of redirecting when opened from a link', fakeAsync(() => {
        const { component } = create();

        respond(order('AwaitingPayment', 'https://stripe/pay'));

        expect(assign).not.toHaveBeenCalled();
        expect(component.canPay()).toBeTrue();
        expect(component.polling()).toBeFalse();
        component.pay();
        expect(assign).toHaveBeenCalledWith('https://stripe/pay');
    }));

    it('keeps polling after Stripe returns until the order is paid', fakeAsync(() => {
        const { component } = create({ payment: 'success' });

        respond(order('AwaitingPayment', 'https://stripe/pay'));
        expect(component.polling()).toBeTrue();
        tick(POLL_INTERVAL_MS);
        respond(order('Paid'));

        expect(component.order()?.status).toBe('Paid');
        expect(component.polling()).toBeFalse();
        expect(assign).not.toHaveBeenCalled();
    }));

    it('stops polling on a final state', fakeAsync(() => {
        const { component } = create({ pay: '1' });

        respond(order('Rejected'));

        expect(component.polling()).toBeFalse();
        expect(component.order()?.failureReason).toBe('Not enough stock.');
        expect(assign).not.toHaveBeenCalled();
    }));

    for (const status of ['Shipped', 'Done'] as const) {
        it(`does not poll a ${status} order`, fakeAsync(() => {
            const { component } = create({ payment: 'success' });

            respond(order(status));

            expect(component.polling()).toBeFalse();
            expect(component.trackingUrl(component.order()!.trackingNumber!)).toBe('https://auspost.com.au/mypost/track/details/33ABC');
        }));
    }

    it('gives up after the last poll and says so', fakeAsync(() => {
        const { component } = create();

        respond(order('Submitted'));
        for (let i = 0; i < MAX_POLLS; i++) {
            tick(POLL_INTERVAL_MS);
            respond(order('Submitted'));
        }

        expect(component.polling()).toBeFalse();
        expect(component.timedOut()).toBeTrue();
    }));

    it('says when the order does not exist', fakeAsync(() => {
        const { component } = create();

        http.expectOne('/api/orders/o1').flush(null, { status: 404, statusText: 'Not Found' });
        flushMicrotasks();

        expect(component.error()).toBe('Order not found. Please check the link.');
        expect(component.polling()).toBeFalse();
    }));
});
