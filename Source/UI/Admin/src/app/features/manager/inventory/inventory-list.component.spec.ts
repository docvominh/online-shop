import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { InventoryListComponent, InventoryRow } from './inventory-list.component';

describe('InventoryListComponent', () => {
    let http: HttpTestingController;
    const product = (id: string, name: string) => ({ id, name, friendlyUrl: id, productImage: '', price: 10, publish: true, tags: [] });

    async function render() {
        TestBed.configureTestingModule({ imports: [InventoryListComponent], providers: [provideHttpClient(), provideHttpClientTesting()] });
        http = TestBed.inject(HttpTestingController);
        const fixture = TestBed.createComponent(InventoryListComponent);
        fixture.detectChanges();
        http.expectOne('/api/manager/products').flush([product('p1', 'Cable'), product('p2', 'Switch')]);
        http.expectOne('/api/manager/stock').flush([{ productId: 'p1', onHand: 5, reserved: 2, available: 3 }]);
        await fixture.whenStable();
        return fixture.componentInstance;
    }
    const row = (component: InventoryListComponent, id: string): InventoryRow => component.table.rows().find(r => r.product.id === id)!;
    afterEach(() => http.verify());

    it('joins every product with its stock, showing products without a stock record as untracked', async () => {
        const component = await render();
        expect(row(component, 'p1').stock?.available).toBe(3);
        expect(row(component, 'p1').onHand).toBe(5);
        expect(row(component, 'p2').stock).toBeNull();
        expect(row(component, 'p2').onHand).toBe(0);
    });

    it('enables Save only for a changed whole number of zero or more', async () => {
        const component = await render();
        expect(component.canSave(row(component, 'p1'))).toBeFalse();
        for (const invalid of [null, -1, 2.5]) {
            component.edit('p1', invalid);
            expect(component.canSave(row(component, 'p1')))
                .withContext(String(invalid))
                .toBeFalse();
        }
        component.edit('p1', 0);
        expect(component.canSave(row(component, 'p1'))).toBeTrue();
    });

    it('saves the units on hand and updates the row from the response', async () => {
        const component = await render();
        component.edit('p2', 7);

        const saving = component.save(row(component, 'p2'));
        const request = http.expectOne('/api/manager/stock/p2');
        expect(request.request.body).toEqual({ onHand: 7 });
        request.flush({ productId: 'p2', onHand: 7, reserved: 0, available: 7 });
        await saving;

        expect(row(component, 'p2').stock?.available).toBe(7);
        expect(component.canSave(row(component, 'p2'))).toBeFalse();
    });

    it('shows why on hand can not go below the reserved units', async () => {
        const component = await render();
        component.edit('p1', 1);

        const saving = component.save(row(component, 'p1'));
        http.expectOne('/api/manager/stock/p1').flush(
            { errors: { OnHand: ["2 units are reserved for unpaid orders, so on hand can't go below that."] } },
            { status: 400, statusText: 'Bad Request' },
        );
        await saving;

        expect(row(component, 'p1').error).toContain('2 units are reserved');
        expect(row(component, 'p1').stock?.onHand).toBe(5);
    });

    it('asks to reload when an order changed the stock while saving', async () => {
        const component = await render();
        component.edit('p1', 9);

        const saving = component.save(row(component, 'p1'));
        http.expectOne('/api/manager/stock/p1').flush(
            { detail: 'Stock changed while you were editing. Reload and try again.' },
            { status: 409, statusText: 'Conflict' },
        );
        await saving;

        expect(row(component, 'p1').error).toBe('Stock changed while you were editing. Reload and try again.');
        expect(row(component, 'p1').saving).toBeFalse();
    });

    it('clears the row error when the value is edited again', async () => {
        const component = await render();
        component.edit('p1', 9);
        const saving = component.save(row(component, 'p1'));
        http.expectOne('/api/manager/stock/p1').flush(null, { status: 500, statusText: 'Server Error' });
        await saving;
        expect(row(component, 'p1').error).toBe('Unable to save the stock.');

        component.edit('p1', 10);
        expect(row(component, 'p1').error).toBe('');
    });
});
