import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { OrderLinesComponent } from '../order-lines/order-lines.component';
import { OrderTotalsComponent } from '../order-totals/order-totals.component';
import { OrderDetail, OrderStatus } from '../order.models';
import { OrderService } from '../order.service';
import { trackingUrl } from '@shop/shared';

// Sends the browser to Stripe; wrapped so tests can replace it.
export const browser = { assign: (url: string) => window.location.assign(url) };

export const POLL_INTERVAL_MS = 2000;
// About a minute; the saga normally needs a second or two, the Stripe webhook a few more.
export const MAX_POLLS = 30;

const FINAL: readonly OrderStatus[] = ['Paid', 'Shipped', 'Done', 'Rejected', 'Cancelled'];

// The order a guest reaches by its link. After checkout (?pay=1) it waits for the payment page and goes straight to
// Stripe; back from Stripe (?payment=success) it waits for the webhook to mark the order paid.
@Component({
    selector: 'app-order-detail',
    standalone: true,
    imports: [RouterLink, OrderLinesComponent, OrderTotalsComponent],
    templateUrl: './order-detail.component.html',
})
export class OrderDetailComponent {
    private readonly orders = inject(OrderService);
    private readonly router = inject(Router);
    private readonly route = inject(ActivatedRoute).snapshot;
    readonly orderId = this.route.paramMap.get('orderId')!;
    // Read once, then dropped from the URL, so a reload or Back from Stripe never redirects again.
    private readonly autoPay = this.route.queryParamMap.get('pay') === '1';
    readonly returnedPaid = this.route.queryParamMap.get('payment') === 'success';
    readonly order = signal<OrderDetail | null>(null);
    readonly error = signal('');
    readonly polling = signal(false);
    readonly timedOut = signal(false);
    readonly redirecting = signal(false);
    readonly canPay = computed(() => this.order()?.status === 'AwaitingPayment' && !!this.order()?.paymentUrl);
    readonly trackingUrl = trackingUrl;
    private polls = 0;
    private timer?: ReturnType<typeof setTimeout>;

    constructor() {
        inject(DestroyRef).onDestroy(() => clearTimeout(this.timer));
        if (this.autoPay) {
            this.router.navigate([], { relativeTo: inject(ActivatedRoute), queryParams: { pay: null }, queryParamsHandling: 'merge', replaceUrl: true });
        }
        this.load();
    }

    pay(): void {
        const url = this.order()?.paymentUrl;
        if (!url) return;
        this.redirecting.set(true);
        browser.assign(url);
    }

    private async load(): Promise<void> {
        clearTimeout(this.timer);
        try {
            const order = await this.orders.order(this.orderId);
            this.order.set(order);
            this.error.set('');
            if (this.autoPay && this.canPay()) {
                this.polling.set(false);
                this.pay();
                return;
            }
            this.scheduleIfWaiting(order);
        } catch (error) {
            this.polling.set(false);
            this.error.set(
                error instanceof HttpErrorResponse && error.status === 404
                    ? 'Order not found. Please check the link.'
                    : 'Unable to load your order. Please try again.',
            );
        }
    }

    // Polls while the saga still has a step to take that this page is waiting for.
    private scheduleIfWaiting(order: OrderDetail): void {
        // Not final, and either no payment page yet or back from Stripe before its webhook arrived.
        const waiting = !FINAL.includes(order.status) && (!order.paymentUrl || this.returnedPaid);
        if (waiting && this.polls < MAX_POLLS) {
            this.polls++;
            this.polling.set(true);
            this.timer = setTimeout(() => this.load(), POLL_INTERVAL_MS);
        } else {
            this.polling.set(false);
            this.timedOut.set(waiting);
        }
    }
}
