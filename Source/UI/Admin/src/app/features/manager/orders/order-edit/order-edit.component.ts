import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { AddressFormComponent, PricePipe, ShippingAddress, addressErrors, trackingUrl } from '@shop/shared';
import { environment } from '../../../../../environments/environment';
import { ManagedOrder } from '../../manager.models';
import { ManagerService } from '../../manager.service';
import { statusClass } from '../order-status';

// How Mark as paid waits for the saga to turn the order Paid; a setting so tests needn't wait.
export const markPaidPolling = { intervalMs: 1000, attempts: 5 };

// One order: mark a bank transfer paid, ship it (Paid → Shipped with a tracking number → Done) and fix the customer's
// address before it ships.
@Component({
    selector: 'app-order-edit',
    standalone: true,
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [DatePipe, FormsModule, RouterLink, AddressFormComponent, PricePipe],
    templateUrl: './order-edit.component.html',
})
export class OrderEditComponent {
    private readonly manager = inject(ManagerService);
    readonly orderNumber = Number(inject(ActivatedRoute).snapshot.paramMap.get('orderNumber'));
    readonly storeUrl = environment.storeUrl;
    readonly statusClass = statusClass;
    readonly trackingUrl = trackingUrl;
    readonly order = signal<ManagedOrder | null>(null);
    // Edited copies; the order itself only changes from the server's answers.
    readonly address = signal<ShippingAddress | null>(null);
    readonly trackingNumber = signal('');
    readonly saving = signal(false);
    readonly error = signal('');
    readonly message = signal('');
    readonly fieldErrors = signal<Record<string, string>>({});

    // Open while the admin confirms the bank transfer arrived.
    readonly confirmingPaid = signal(false);

    // Only by bank transfer: a card payment marks the order paid by itself.
    readonly canMarkPaid = computed(() => this.order()?.status === 'AwaitingPayment');
    readonly canShip = computed(() => ['Paid', 'Shipped'].includes(this.order()?.status ?? ''));
    readonly canComplete = computed(() => this.order()?.status === 'Shipped');
    // The parcel has left with this address.
    readonly addressLocked = computed(() => !!this.order()?.shippedOn);
    // Stops Mark as paid's polling once the admin leaves the page.
    private destroyed = false;

    constructor() {
        inject(DestroyRef).onDestroy(() => (this.destroyed = true));
        this.load();
    }

    saveAddress(): Promise<void> {
        return this.run(() => this.manager.changeAddress(this.orderNumber, this.address()!), 'Address saved.');
    }

    ship(): Promise<void> {
        const first = this.order()?.status === 'Paid';
        return this.run(
            () => this.manager.shipOrder(this.orderNumber, this.trackingNumber().trim()),
            first ? 'Marked shipped. The customer has been emailed the tracking number.' : 'Tracking number updated.',
        );
    }

    async markPaid(): Promise<void> {
        if (this.saving()) return;
        this.saving.set(true);
        this.error.set('');
        this.message.set('');
        try {
            let order = await this.manager.markPaid(this.orderNumber);
            for (let i = 0; i < markPaidPolling.attempts && order.status === 'AwaitingPayment'; i++) {
                await new Promise(resolve => setTimeout(resolve, markPaidPolling.intervalMs));
                if (this.destroyed) return;
                order = await this.manager.order(this.orderNumber);
            }
            this.show(order);
            this.message.set(
                order.status === 'AwaitingPayment'
                    ? 'Marking paid… Refresh the page in a moment.'
                    : 'Marked paid. The customer has been emailed the payment confirmation.',
            );
        } catch (error) {
            this.error.set(problemDetail(error) ?? 'Unable to mark the order paid.');
        } finally {
            this.confirmingPaid.set(false);
            this.saving.set(false);
        }
    }

    complete(): Promise<void> {
        return this.run(() => this.manager.completeOrder(this.orderNumber), 'Marked done.');
    }

    private async run(change: () => Promise<ManagedOrder>, done: string): Promise<void> {
        if (this.saving()) return;
        this.saving.set(true);
        this.error.set('');
        this.message.set('');
        this.fieldErrors.set({});
        try {
            this.show(await change());
            this.message.set(done);
        } catch (error) {
            const { fields, general } = addressErrors(error);
            this.fieldErrors.set(fields);
            this.error.set(
                problemDetail(error) ?? (general.join(' ') || (Object.keys(fields).length ? 'Please check the highlighted fields.' : 'Update failed.')),
            );
        } finally {
            this.saving.set(false);
        }
    }

    private async load(): Promise<void> {
        try {
            this.show(await this.manager.order(this.orderNumber));
        } catch (error) {
            this.error.set(error instanceof HttpErrorResponse && error.status === 404 ? `Order ${this.orderNumber} not found.` : 'Unable to load the order.');
        }
    }

    private show(order: ManagedOrder): void {
        this.order.set(order);
        this.address.set({ ...order.customer });
        this.trackingNumber.set(order.trackingNumber ?? '');
    }
}

// 409 from Order.Api: the order's status doesn't allow the change, e.g. shipping an unpaid order.
function problemDetail(error: unknown): string | null {
    return error instanceof HttpErrorResponse && error.status === 409 ? (error.error?.detail ?? null) : null;
}
