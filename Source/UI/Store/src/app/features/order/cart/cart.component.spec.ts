import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Router, provideRouter } from '@angular/router';
import { CART_STORAGE_KEY, CartService } from '../../../core/cart.service';
import { CartQuote } from '../order.models';
import { CartComponent } from './cart.component';

describe('CartComponent', () => {
    let http: HttpTestingController;
    const line = (productId: string, quantity = 1, available = 10) => ({
        productId,
        friendlyUrl: productId,
        name: productId,
        productImage: 'x.png',
        largeItem: false,
        unitPrice: 10,
        quantity,
        subtotal: 10 * quantity,
        available,
    });
    const quoteOf = (...items: ReturnType<typeof line>[]): CartQuote => ({ items, subtotal: 10, gstTax: 1, shippingFee: 14, total: 25 });

    async function render(cart: { id: string; quantity: number }[]) {
        localStorage.setItem(CART_STORAGE_KEY, JSON.stringify(cart));
        TestBed.configureTestingModule({ imports: [CartComponent], providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
        http = TestBed.inject(HttpTestingController);
        const fixture = TestBed.createComponent(CartComponent);
        fixture.detectChanges();
        return { fixture, component: fixture.componentInstance };
    }

    async function flushQuote(fixture: { whenStable(): Promise<unknown> }, quote: CartQuote) {
        http.expectOne('/api/orders/quote').flush(quote);
        await fixture.whenStable();
    }

    afterEach(() => {
        // The address form asks for countries once the cart has items.
        http.match('/api/countries').forEach(request => request.flush([]));
        http.verify();
        localStorage.removeItem(CART_STORAGE_KEY);
    });

    it('shows an empty cart without asking the server', async () => {
        const { component } = await render([]);
        expect(component.quote()?.items).toEqual([]);
    });

    it('prices the cart and re-prices when a quantity changes', async () => {
        const { fixture, component } = await render([{ id: 'p1', quantity: 1 }]);
        await flushQuote(fixture, quoteOf(line('p1')));
        expect(component.quote()?.total).toBe(25);

        component.setQuantity('p1', '3');
        fixture.detectChanges();
        const request = http.expectOne('/api/orders/quote');
        expect(request.request.body.items).toEqual([{ productId: 'p1', quantity: 3 }]);
        request.flush(quoteOf(line('p1', 3)));
        await fixture.whenStable();
        expect(component.quote()?.items[0].quantity).toBe(3);
    });

    it('flags a line asking for more than is available and blocks checkout', async () => {
        const { fixture, component } = await render([{ id: 'p1', quantity: 4 }]);
        await flushQuote(fixture, quoteOf(line('p1', 4, 2)));
        fixture.detectChanges();
        const element = fixture.nativeElement as HTMLElement;

        expect(component.hasShortLine()).toBeTrue();
        expect(element.textContent).toContain('Only 2 left');
        expect(element.querySelector<HTMLButtonElement>('button[type="submit"]')!.disabled).toBeTrue();
        await component.checkout();
        http.expectNone('/api/orders');
    });

    it('caps a quantity at what is available', async () => {
        const { fixture, component } = await render([{ id: 'p1', quantity: 1 }]);
        await flushQuote(fixture, quoteOf(line('p1', 1, 3)));

        component.setQuantity('p1', '9');

        expect(TestBed.inject(CartService).items()).toEqual([{ id: 'p1', quantity: 3 }]);
        fixture.detectChanges();
        http.expectOne('/api/orders/quote').flush(quoteOf(line('p1', 3, 3)));
        await fixture.whenStable();
        expect(component.hasShortLine()).toBeFalse();
    });

    it('removes products the quote left out, and says so', async () => {
        const { fixture, component } = await render([
            { id: 'p1', quantity: 1 },
            { id: 'gone', quantity: 1 },
        ]);
        await flushQuote(fixture, quoteOf(line('p1')));
        fixture.detectChanges();
        http.expectOne('/api/orders/quote').flush(quoteOf(line('p1')));
        await fixture.whenStable();

        expect(TestBed.inject(CartService).items()).toEqual([{ id: 'p1', quantity: 1 }]);
        expect(component.notice()).toContain('no longer available');
    });

    it('places the order, clears the cart and opens the order page ready to pay', async () => {
        const { fixture, component } = await render([{ id: 'p1', quantity: 2 }]);
        await flushQuote(fixture, quoteOf(line('p1', 2)));
        const navigate = spyOn(TestBed.inject(Router), 'navigate').and.resolveTo(true);

        const checkout = component.checkout();
        const request = http.expectOne('/api/orders');
        expect(request.request.body.items).toEqual([{ productId: 'p1', quantity: 2 }]);
        request.flush({ orderId: 'o1' }, { status: 202, statusText: 'Accepted' });
        await checkout;

        expect(TestBed.inject(CartService).items()).toEqual([]);
        expect(navigate).toHaveBeenCalledWith(['/order', 'o1']);
    });

    it('shows address errors by field and keeps the cart', async () => {
        const { fixture, component } = await render([{ id: 'p1', quantity: 1 }]);
        await flushQuote(fixture, quoteOf(line('p1')));

        const checkout = component.checkout();
        http.expectOne('/api/orders').flush(
            { errors: { 'Customer.PostCode': ['PostCode is not valid for the selected country'] } },
            { status: 400, statusText: 'Bad Request' },
        );
        await checkout;

        expect(component.fieldErrors()).toEqual({ postCode: 'PostCode is not valid for the selected country' });
        expect(component.error()).toBe('Please check your shipping address.');
        expect(TestBed.inject(CartService).items().length).toBe(1);
    });

    it('shows a general error when products became unavailable at checkout', async () => {
        const { fixture, component } = await render([{ id: 'p1', quantity: 1 }]);
        await flushQuote(fixture, quoteOf(line('p1')));

        const checkout = component.checkout();
        http.expectOne('/api/orders').flush({ errors: { Items: ['Some products are gone.'] } }, { status: 400, statusText: 'Bad Request' });
        await checkout;

        expect(component.fieldErrors()).toEqual({});
        expect(component.error()).toBe('Some products are gone.');
    });
});
