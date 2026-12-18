import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ManagedProduct } from '../../manager.models';
import { ManagerService } from '../../manager.service';
import { TableState } from '../../table-state';
import { TableControlsComponent } from '../../table-controls.component';
import { PricePipe } from '@shop/shared';
import { environment } from '../../../../../environments/environment';

@Component({
    selector: 'app-product-list',
    standalone: true,
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [DatePipe, RouterLink, PricePipe, TableControlsComponent],
    templateUrl: './product-list.component.html',
})
export class ProductListComponent {
    private readonly manager = inject(ManagerService);
    readonly table = new TableState<ManagedProduct>(product => [product.name, product.shortDescription, ...product.tags.map(tag => tag.name)].join(' '));
    readonly error = signal('');

    constructor() {
        this.load();
    }

    // The product's page in the Store (catalog route product/:url).
    previewUrl(product: ManagedProduct): string {
        return `${environment.storeUrl}/product/${encodeURIComponent(product.friendlyUrl)}`;
    }

    private async load(): Promise<void> {
        try {
            // Newest first, as Product.Api returns them.
            this.table.rows.set(await this.manager.products());
        } catch {
            this.error.set('Unable to load products.');
        }
    }
}
