import { Component, effect, inject, signal, untracked } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { CartItem, CartService, MAX_QUANTITY } from '../../../core/cart.service';
import { PricePipe } from '../../../shared/price.pipe';
import { addressErrors } from '../../../shared/address-errors';
import { AddressFormComponent, emptyAddress } from '../address-form/address-form.component';
import { OrderTotalsComponent } from '../order-totals/order-totals.component';
import { CartQuote, ShippingAddress } from '../order.models';
import { OrderService } from '../order.service';

@Component({
    selector: 'app-cart',
    standalone: true,
    imports: [FormsModule, RouterLink, PricePipe, OrderTotalsComponent, AddressFormComponent],
    templateUrl: './cart.component.html',
    styleUrl: './cart.component.scss',
})
export class CartComponent {
    private readonly orders = inject(OrderService);
    private readonly router = inject(Router);
    readonly cart = inject(CartService);
    readonly maxQuantity = MAX_QUANTITY;
    readonly quote = signal<CartQuote | null>(null);
    readonly busy = signal(false);
    readonly error = signal('');
    readonly notice = signal('');
    // Server validation messages keyed by address field, e.g. 'firstName'.
    readonly fieldErrors = signal<Record<string, string>>({});
    address: ShippingAddress = emptyAddress();
    private quoteRequest = 0;

    constructor() {
        // Re-price whenever the cart changes, here or in another tab.
        effect(() => {
            const items = this.cart.items();
            untracked(() => this.loadQuote(items));
        });
    }

    setQuantity(productId: string, value: unknown): void {
        const quantity = Math.min(MAX_QUANTITY, Math.max(1, Math.trunc(Number(value)) || 1));
        this.cart.setQuantity(productId, quantity);
    }

    async checkout(): Promise<void> {
        if (this.busy()) return;
        this.busy.set(true);
        this.error.set('');
        this.fieldErrors.set({});
        try {
            const orderId = await this.orders.checkout(this.cart.items(), this.address);
            // The order is placed, so the cart is done with.
            this.cart.clear();
            // pay=1: the order page goes straight on to Stripe once the payment page is ready.
            await this.router.navigate(['/order', orderId], { queryParams: { pay: 1 } });
        } catch (error) {
            this.showCheckoutErrors(error);
        } finally {
            this.busy.set(false);
        }
    }

    private async loadQuote(items: readonly CartItem[]): Promise<void> {
        const request = ++this.quoteRequest;
        if (items.length === 0) {
            this.quote.set({ items: [], subtotal: 0, gstTax: 0, shippingFee: 0, total: 0 });
            return;
        }
        try {
            const quote = await this.orders.quote(items);
            // Ignore a slower response for an older cart.
            if (request !== this.quoteRequest) return;
            this.error.set('');
            this.quote.set(quote);
            // Gone or unpublished since it was added: drop it, or checkout would keep failing on a line nobody can see.
            const missing = items.filter(item => !quote.items.some(line => line.productId === item.id));
            if (missing.length) {
                this.notice.set('Some products are no longer available and were removed from your cart.');
                missing.forEach(item => this.cart.remove(item.id));
            }
        } catch {
            if (request === this.quoteRequest) this.error.set('Unable to load your cart. Please try again.');
        }
    }

    private showCheckoutErrors(error: unknown): void {
        const { fields, general } = addressErrors(error, 'Customer.');
        this.fieldErrors.set(fields);
        this.error.set(
            general.join(' ') || (Object.keys(fields).length ? 'Please check your shipping address.' : 'Unable to place your order. Please try again.'),
        );
    }
}
