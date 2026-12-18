import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ButtonLinkDirective, PricePipe } from '@shop/shared';
import { environment } from '../../../../../environments/environment';
import { ManagedOrderSummary } from '../../manager.models';
import { ManagerService } from '../../manager.service';
import { statusClass } from '../order-status';

@Component({
    selector: 'app-order-list',
    standalone: true,
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [DatePipe, RouterLink, PricePipe, ButtonLinkDirective],
    templateUrl: './order-list.component.html',
})
export class OrderListComponent {
    private readonly manager = inject(ManagerService);
    readonly storeUrl = environment.storeUrl;
    readonly statusClass = statusClass;
    readonly orders = signal<ManagedOrderSummary[]>([]);
    readonly search = signal('');
    // The search the list shows, so the "last 100" note doesn't change while typing.
    readonly searched = signal('');
    readonly error = signal('');
    // The order awaiting confirmation in the delete modal.
    readonly deleting = signal<ManagedOrderSummary | null>(null);
    readonly busy = signal(false);

    constructor() {
        this.load();
    }

    // Searches on the server, which also covers orders older than the last 100.
    async load(): Promise<void> {
        const search = this.search().trim();
        this.error.set('');
        try {
            this.orders.set(await this.manager.orders(search));
            this.searched.set(search);
        } catch {
            this.error.set('Unable to load orders.');
        }
    }

    askDelete(order: ManagedOrderSummary): void {
        this.error.set('');
        this.deleting.set(order);
    }

    closeDelete(): void {
        if (!this.busy()) this.deleting.set(null);
    }

    async confirmDelete(): Promise<void> {
        const order = this.deleting();
        if (!order || this.busy()) return;
        this.busy.set(true);
        try {
            await this.manager.deleteOrder(order.orderNumber);
            this.orders.update(orders => orders.filter(existing => existing.orderNumber !== order.orderNumber));
            this.deleting.set(null);
        } catch {
            this.error.set(`Unable to delete order ${order.orderNumber}.`);
        } finally {
            this.busy.set(false);
        }
    }
}
