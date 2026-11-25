import { TestBed, fakeAsync, flushMicrotasks, tick } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { OrderDetail, OrderStatus } from '../order.models';
import { MAX_POLLS, OrderDetailComponent, POLL_INTERVAL_MS, browser } from './order-detail.component';

describe('OrderDetailComponent', () => {
    let http: HttpTestingController;
    let assign: jasmine.Spy;

    const order = (status: OrderStatus, paymentUrl: string | null = null, failureReason: string | null = null): OrderDetail => ({
        orderId: 'o1',
        orderNumber: 1042,
        status,
        trackingNumber: status === 'Shipped' || status === 'Done' ? '33ABC' : null,
        paymentUrl,
        failureReason: status === 'Rejected' ? 'Not enough stock.' : failureReason,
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
        const fixture = TestBed.createComponent(OrderDetailComponent);
        return { component: fixture.componentInstance, fixture, element: fixture.nativeElement as HTMLElement };
    }

    function clickPayByCard(component: OrderDetailComponent) {
        component.payByCard();
        const request = http.expectOne('/api/orders/o1/pay-by-card');
        expect(request.request.method).toBe('POST');
        request.flush(null, { status: 202, statusText: 'Accepted' });
        flushMicrotasks();
    }

    function respond(detail: OrderDetail) {
        http.expectOne('/api/orders/o1').flush(detail);
        flushMicrotasks();
    }

    afterEach(() => http.verify());

    it('offers card and bank transfer after checkout, without going to Stripe', fakeAsync(() => {
        const { component, fixture, element } = create();

        respond(order('Submitted'));
        expect(component.polling()).toBeTrue();
        tick(POLL_INTERVAL_MS);
        respond(order('AwaitingPayment'));
        fixture.detectChanges();

        expect(component.polling()).toBeFalse();
        expect(assign).not.toHaveBeenCalled();
        expect(element.querySelector('.pay-card')).not.toBeNull();
        expect(element.querySelector('.pay-bank')).not.toBeNull();
        expect(element.querySelector('.bank-details')).toBeNull();
    }));

    it('shows the bank details with the order number as reference', fakeAsync(() => {
        const { fixture, element } = create();
        respond(order('AwaitingPayment'));
        fixture.detectChanges();

        element.querySelector<HTMLButtonElement>('.pay-bank')!.click();
        fixture.detectChanges();

        const details = element.querySelector('.bank-details')!.textContent!;
        expect(details).toContain('083-004');
        expect(details).toContain('879-416-479');
        expect(details).toContain('QP GLOBAL TRADING PTY LTD');
        expect(details).toContain('order number 1042 as the payment reference');
        expect(details).toContain('$25');
        expect(assign).not.toHaveBeenCalled();
    }));

    it('asks for a card session, waits for its page, then goes to Stripe', fakeAsync(() => {
        const { component } = create();
        respond(order('AwaitingPayment'));

        clickPayByCard(component);
        expect(component.redirecting()).toBeTrue();
        tick(POLL_INTERVAL_MS);
        respond(order('AwaitingPayment'));
        tick(POLL_INTERVAL_MS);
        respond(order('AwaitingPayment', 'https://stripe/pay'));

        expect(assign).toHaveBeenCalledWith('https://stripe/pay');
    }));

    it('does not reuse a payment page read before the click', fakeAsync(() => {
        const { component } = create();
        respond(order('AwaitingPayment', 'https://stripe/old'));
        expect(assign).not.toHaveBeenCalled();

        clickPayByCard(component);
        expect(assign).not.toHaveBeenCalled();
        tick(POLL_INTERVAL_MS);
        respond(order('AwaitingPayment', 'https://stripe/new'));

        expect(assign).toHaveBeenCalledOnceWith('https://stripe/new');
    }));

    it('shows why card payment could not start and lets the customer try again', fakeAsync(() => {
        const { component, fixture, element } = create();
        respond(order('AwaitingPayment'));

        clickPayByCard(component);
        tick(POLL_INTERVAL_MS);
        respond(order('AwaitingPayment', null, 'Card payment could not be started. Please try again or pay by bank transfer.'));
        fixture.detectChanges();

        expect(component.redirecting()).toBeFalse();
        expect(component.polling()).toBeFalse();
        expect(element.querySelector('[role="status"]')!.textContent).toContain('Card payment could not be started');
        expect(element.querySelector<HTMLButtonElement>('.pay-card')!.disabled).toBeFalse();
        expect(assign).not.toHaveBeenCalled();
    }));

    it('says so when card payment cannot be requested', fakeAsync(() => {
        const { component } = create();
        respond(order('AwaitingPayment'));

        component.payByCard();
        http.expectOne('/api/orders/o1/pay-by-card').flush(null, { status: 500, statusText: 'Server Error' });
        flushMicrotasks();

        expect(component.redirecting()).toBeFalse();
        expect(component.error()).toBe('Unable to start card payment. Please try again.');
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

    it('hides the payment options once the order is paid', fakeAsync(() => {
        const { fixture, element } = create();

        respond(order('Paid'));
        fixture.detectChanges();

        expect(element.querySelector('.payment-options')).toBeNull();
    }));

    it('stops polling on a final state', fakeAsync(() => {
        const { component } = create();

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
