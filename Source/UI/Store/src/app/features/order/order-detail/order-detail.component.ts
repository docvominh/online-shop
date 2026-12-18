import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { BUSINESS, PricePipe, trackingUrl } from '@shop/shared';
import { OrderLinesComponent } from '../order-lines/order-lines.component';
import { OrderTotalsComponent } from '../order-totals/order-totals.component';
import { OrderDetail, OrderStatus } from '../order.models';
import { OrderService } from '../order.service';

// Sends the browser to Stripe; wrapped so tests can replace it.
export const browser = { assign: (url: string) => window.location.assign(url) };

export const POLL_INTERVAL_MS = 2000;
// About a minute; the saga normally needs a second or two, the Stripe webhook a few more.
export const MAX_POLLS = 30;

const FINAL: readonly OrderStatus[] = ['Paid', 'Shipped', 'Done', 'Rejected', 'Cancelled'];

export const CARD_BRANDS = [
    { name: 'Visa', src: 'https://js.stripe.com/v3/fingerprinted/img/visa-729c05c240c4bdb47b03ac81d9945bfe.svg' },
    { name: 'MasterCard', src: 'https://js.stripe.com/v3/fingerprinted/img/mastercard-4d8844094130711885b5e41b28c9848f.svg' },
    { name: 'American Express', src: 'https://js.stripe.com/v3/fingerprinted/img/amex-a49b82f46c5cd6a96a6e418a6ca1717c.svg' },
];

// The order a guest reaches by its link, right after checkout or later from the email. While the order awaits
// payment it offers card (a Stripe Checkout session opened on request) or bank transfer (the shop's details; the admin
// marks the order paid once the money arrives). Back from Stripe (?payment=success) it waits for the webhook.
@Component({
    selector: 'app-order-detail',
    standalone: true,
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [RouterLink, PricePipe, OrderLinesComponent, OrderTotalsComponent],
    templateUrl: './order-detail.component.html',
})
export class OrderDetailComponent {
    private readonly orders = inject(OrderService);
    private readonly route = inject(ActivatedRoute).snapshot;
    readonly orderId = this.route.paramMap.get('orderId')!;
    readonly returnedPaid = this.route.queryParamMap.get('payment') === 'success';
    readonly bank = BUSINESS.bank;
    readonly cardBrands = CARD_BRANDS;
    readonly trackingUrl = trackingUrl;
    readonly order = signal<OrderDetail | null>(null);
    readonly error = signal('');
    readonly polling = signal(false);
    readonly timedOut = signal(false);
    // Pay by card was clicked: waiting for the Stripe page, then going there.
    readonly redirecting = signal(false);
    readonly showBank = signal(false);
    private polls = 0;
    private timer?: ReturnType<typeof setTimeout>;

    constructor() {
        inject(DestroyRef).onDestroy(() => clearTimeout(this.timer));
        this.load();
    }

    async payByCard(): Promise<void> {
        if (this.redirecting()) return;
        this.redirecting.set(true);
        this.error.set('');
        try {
            await this.orders.payByCard(this.orderId);
            // The saga clears any old payment page first, so the next read is the session for this click.
            this.polls = 0;
            this.schedule();
        } catch {
            this.redirecting.set(false);
            this.error.set('Unable to start card payment. Please try again.');
        }
    }

    private async load(): Promise<void> {
        clearTimeout(this.timer);
        try {
            const order = await this.orders.order(this.orderId);
            this.order.set(order);
            this.error.set('');
            if (this.redirecting() && order.status === 'AwaitingPayment' && order.paymentUrl) {
                this.polling.set(false);
                browser.assign(order.paymentUrl);
                return;
            }
            // Card payment could not start (the reason is shown), or the order moved on.
            if (this.redirecting() && (order.failureReason || order.status !== 'AwaitingPayment')) this.redirecting.set(false);
            this.scheduleIfWaiting(order);
        } catch (error) {
            this.polling.set(false);
            this.redirecting.set(false);
            this.error.set(
                error instanceof HttpErrorResponse && error.status === 404
                    ? 'Order not found. Please check the link.'
                    : 'Unable to load your order. Please try again.',
            );
        }
    }

    // Polls while the saga still has a step to take that this page is waiting for: the stock check, the Stripe page
    // after Pay by card, or the payment after coming back from Stripe.
    private scheduleIfWaiting(order: OrderDetail): void {
        const waiting = !FINAL.includes(order.status) && (order.status === 'Submitted' || this.redirecting() || this.returnedPaid);
        if (waiting && this.polls < MAX_POLLS) {
            this.schedule();
        } else {
            this.polling.set(false);
            this.timedOut.set(waiting);
            this.redirecting.set(false);
        }
    }

    private schedule(): void {
        this.polls++;
        this.polling.set(true);
        this.timer = setTimeout(() => this.load(), POLL_INTERVAL_MS);
    }
}
