import { OrderStatus } from '../manager.models';

// Bulma tag colour for an order's status: red when it went nowhere, orange while it waits for the customer or for the
// shop to ship it, green once it is on its way.
export function statusClass(status: OrderStatus): string {
    switch (status) {
        case 'Rejected':
        case 'Cancelled':
            return 'is-danger';
        case 'Shipped':
        case 'Done':
            return 'is-success';
        case 'Paid':
            return 'is-warning';
        default:
            return 'is-light';
    }
}
