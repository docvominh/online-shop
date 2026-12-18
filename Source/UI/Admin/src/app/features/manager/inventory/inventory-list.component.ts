import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { FormsModule } from '@angular/forms';
import { addressErrors } from '@shop/shared';
import { ManagedProduct, StockLevel } from '../manager.models';
import { ManagerService } from '../manager.service';
import { TableState } from '../table-state';
import { TableControlsComponent } from '../table-controls.component';

// One product with its stock. stock is null until the product has a stock record (it can't be ordered before that).
export interface InventoryRow {
    product: ManagedProduct;
    stock: StockLevel | null;
    // The value in the On hand box.
    onHand: number | null;
    saving: boolean;
    error: string;
}

@Component({
    selector: 'app-inventory-list',
    standalone: true,
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [FormsModule, TableControlsComponent],
    templateUrl: './inventory-list.component.html',
})
export class InventoryListComponent {
    private readonly manager = inject(ManagerService);
    readonly table = new TableState<InventoryRow>(row => [row.product.name, row.product.shortDescription].join(' '));
    readonly error = signal('');

    constructor() {
        this.load();
    }

    canSave(row: InventoryRow): boolean {
        const onHand = row.onHand;
        return !row.saving && onHand !== null && Number.isInteger(onHand) && onHand >= 0 && onHand !== (row.stock?.onHand ?? 0);
    }

    edit(productId: string, onHand: number | null): void {
        this.patch(productId, { onHand, error: '' });
    }

    async save(row: InventoryRow): Promise<void> {
        if (!this.canSave(row)) return;
        const id = row.product.id;
        this.patch(id, { saving: true, error: '' });
        try {
            const stock = await this.manager.setStock(id, row.onHand!);
            this.patch(id, { stock, onHand: stock.onHand, saving: false });
        } catch (error) {
            this.patch(id, { saving: false, error: saveError(error) });
        }
    }

    private async load(): Promise<void> {
        try {
            const [products, stock] = await Promise.all([this.manager.products(), this.manager.stock()]);
            const byProduct = new Map(stock.map(level => [level.productId, level]));
            this.table.rows.set(
                products.map(product => {
                    const level = byProduct.get(product.id) ?? null;
                    return { product, stock: level, onHand: level?.onHand ?? 0, saving: false, error: '' };
                }),
            );
        } catch {
            this.error.set('Unable to load the inventory.');
        }
    }

    private patch(productId: string, changes: Partial<InventoryRow>): void {
        this.table.rows.update(rows => rows.map(row => (row.product.id === productId ? { ...row, ...changes } : row)));
    }
}

// 400: on hand below the units reserved for unpaid orders. 409: an order changed the stock while saving.
function saveError(error: unknown): string {
    if (error instanceof HttpErrorResponse && error.status === 409) return error.error?.detail ?? 'Stock changed. Reload and try again.';
    const { fields, general } = addressErrors(error);
    return fields['onHand'] ?? general[0] ?? 'Unable to save the stock.';
}
