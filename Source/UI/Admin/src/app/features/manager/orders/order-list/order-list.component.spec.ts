import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { OrderListComponent } from './order-list.component';
import { ManagedOrderSummary } from '../../manager.models';

describe('OrderListComponent', () => {
    let http: HttpTestingController;
    const summary = (orderNumber: number): ManagedOrderSummary => ({
        orderNumber,
        orderId: `o${orderNumber}`,
        createdOn: '2026-11-21T00:00:00Z',
        status: 'Paid',
        customerName: 'Ann Lee',
        email: 'a@shop.test',
        shippingAddress: '1 Main St',
        items: [{ name: 'Cable', quantity: 1 }],
        total: 25,
    });
    const expectSearch = (search: string) => http.expectOne(request => request.url === '/api/manager/orders' && request.params.get('search') === search);

    async function render() {
        TestBed.configureTestingModule({ imports: [OrderListComponent], providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
        http = TestBed.inject(HttpTestingController);
        const fixture = TestBed.createComponent(OrderListComponent);
        expectSearch('').flush([summary(1043), summary(1042)]);
        await fixture.whenStable();
        return fixture.componentInstance;
    }
    afterEach(() => http.verify());

    it('lists the last orders', async () => {
        const component = await render();
        expect(component.orders().map(order => order.orderNumber)).toEqual([1043, 1042]);
        expect(component.searched()).toBe('');
    });

    it('searches on the server with the trimmed text', async () => {
        const component = await render();
        component.search.set('  ann ');

        const loading = component.load();
        expectSearch('ann').flush([summary(1042)]);
        await loading;

        expect(component.orders().length).toBe(1);
        expect(component.searched()).toBe('ann');
    });

    it('deletes the confirmed order and drops it from the list', async () => {
        const component = await render();
        component.askDelete(component.orders()[1]);

        const deleting = component.confirmDelete();
        const request = http.expectOne('/api/manager/orders/1042');
        expect(request.request.method).toBe('DELETE');
        request.flush(null);
        await deleting;

        expect(component.deleting()).toBeNull();
        expect(component.orders().map(order => order.orderNumber)).toEqual([1043]);
    });

    it('keeps the modal open with an error when the delete fails', async () => {
        const component = await render();
        component.askDelete(component.orders()[0]);

        const deleting = component.confirmDelete();
        http.expectOne('/api/manager/orders/1043').flush(null, { status: 500, statusText: 'Server Error' });
        await deleting;

        expect(component.deleting()?.orderNumber).toBe(1043);
        expect(component.error()).toBe('Unable to delete order 1043.');
        expect(component.orders().length).toBe(2);
    });
});
