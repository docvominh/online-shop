import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Title } from '@angular/platform-browser';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { CartService, MAX_QUANTITY } from '../../../core/cart.service';
import { PricePipe } from '@shop/shared';
import { LaptopFeature, ProductDetail } from '../catalog.models';
import { ARCHITECTURE_NAMES, FEATURE_NAMES, LINE_NAMES, formatSize } from '../laptops/laptop-format';
import { CatalogService } from '../catalog.service';

@Component({
    selector: 'app-product-detail',
    standalone: true,
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [FormsModule, RouterLink, PricePipe, DatePipe],
    templateUrl: './product-detail.component.html',
    styleUrl: './product-detail.component.scss',
})
export class ProductDetailComponent {
    private readonly catalog = inject(CatalogService);
    private readonly title = inject(Title);
    private readonly cart = inject(CartService);
    readonly product = signal<ProductDetail | null>(null);
    readonly error = signal('');
    readonly message = signal<{ type: 'success' | 'danger'; text: string } | null>(null);
    // An admin's draft preview can't be bought: checkout only takes published products.
    readonly canBuy = computed(() => !!this.product() && !this.product()!.draft);
    // What can still go in the cart: the units available, less what the cart already holds. Order.Api checks it again.
    readonly maxAddable = computed(() => {
        const product = this.product();
        if (!product) return 0;
        const inCart = this.cart.items().find(item => item.id === product.id)?.quantity ?? 0;
        return Math.max(0, Math.min(MAX_QUANTITY, product.available - inCart));
    });
    // The quantity box; empty is null.
    readonly quantity = signal<number | null>(1);
    readonly lineNames = LINE_NAMES;
    readonly architectureNames = ARCHITECTURE_NAMES;
    readonly formatSize = formatSize;

    constructor() {
        // The same component is reused when navigating between products.
        inject(ActivatedRoute)
            .paramMap.pipe(takeUntilDestroyed())
            .subscribe(params => this.load(params.get('url')!));
    }

    async load(url: string): Promise<void> {
        this.product.set(null);
        this.error.set('');
        this.message.set(null);
        this.quantity.set(1);
        try {
            const product = await this.catalog.product(url);
            this.product.set(product);
            this.title.setTitle(product.name);
        } catch (error) {
            this.error.set(error instanceof HttpErrorResponse && error.status === 404 ? 'Product not found.' : 'Unable to load the product. Please try again.');
        }
    }

    step(delta: number): void {
        this.quantity.set(Math.min(this.maxAddable(), Math.max(0, (Math.trunc(Number(this.quantity())) || 0) + delta)));
    }

    addToCart(): void {
        if (!this.canBuy() || this.maxAddable() === 0) return;
        const quantity = Number(this.quantity());
        if (!Number.isInteger(quantity) || quantity <= 0 || quantity > MAX_QUANTITY) {
            this.message.set({ type: 'danger', text: `Quantity must be between 1 and ${MAX_QUANTITY}.` });
            return;
        }
        if (quantity > this.maxAddable()) {
            this.message.set({ type: 'danger', text: `Only ${this.maxAddable()} more available.` });
            return;
        }
        this.cart.add(this.product()!.id, quantity);
        this.message.set({ type: 'success', text: `Added ${quantity} to your cart.` });
    }

    featureList(features: LaptopFeature[]): string {
        return features.map(feature => FEATURE_NAMES[feature]).join(', ');
    }
}
