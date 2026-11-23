import { Component, computed, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { FormsModule } from '@angular/forms';
import { Title } from '@angular/platform-browser';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { CartService, MAX_QUANTITY } from '../../../core/cart.service';
import { PricePipe } from '@shop/shared';
import { ProductDetail } from '../catalog.models';
import { CatalogService } from '../catalog.service';

@Component({
    selector: 'app-product-detail',
    standalone: true,
    imports: [FormsModule, RouterLink, PricePipe],
    templateUrl: './product-detail.component.html',
    styleUrl: './product-detail.component.scss',
})
export class ProductDetailComponent {
    private readonly catalog = inject(CatalogService);
    private readonly title = inject(Title);
    private readonly cart = inject(CartService);
    readonly maxQuantity = MAX_QUANTITY;
    readonly product = signal<ProductDetail | null>(null);
    readonly error = signal('');
    readonly message = signal<{ type: 'success' | 'danger'; text: string } | null>(null);
    // An admin's draft preview can't be bought: checkout only takes published products.
    readonly canBuy = computed(() => !!this.product() && !this.product()!.draft);
    quantity = 1;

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
        this.quantity = 1;
        try {
            const product = await this.catalog.product(url);
            this.product.set(product);
            this.title.setTitle(product.name);
        } catch (error) {
            this.error.set(error instanceof HttpErrorResponse && error.status === 404 ? 'Product not found.' : 'Unable to load the product. Please try again.');
        }
    }

    step(delta: number): void {
        this.quantity = Math.min(MAX_QUANTITY, Math.max(0, (Math.trunc(Number(this.quantity)) || 0) + delta));
    }

    addToCart(): void {
        if (!this.canBuy()) return;
        const quantity = Number(this.quantity);
        if (!Number.isInteger(quantity) || quantity <= 0 || quantity > MAX_QUANTITY) {
            this.message.set({ type: 'danger', text: `Quantity must be between 1 and ${MAX_QUANTITY}.` });
            return;
        }
        this.cart.add(this.product()!.id, quantity);
        this.message.set({ type: 'success', text: `Added ${quantity} to your cart.` });
    }
}
