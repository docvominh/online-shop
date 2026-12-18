import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BUSINESS } from '@shop/shared';
import { CatalogService } from '../catalog.service';
import { HomeCategory, ProductSummary } from '../catalog.models';
import { CategorySectionComponent } from '../category-section/category-section.component';
import { CATEGORIES } from '../../../shared/categories';

// Until Product.Api has a home endpoint (best sellers per category), the home page shows products in stock first, then
// the newest.
@Component({
    selector: 'app-home',
    standalone: true,
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [RouterLink, CategorySectionComponent],
    templateUrl: './home.component.html',
    styleUrl: './home.component.scss',
})
export class HomeComponent {
    private readonly catalog = inject(CatalogService);
    readonly business = BUSINESS;
    readonly categories = CATEGORIES;
    readonly products = signal<ProductSummary[] | null>(null);
    readonly latest = computed<HomeCategory | null>(() => {
        const products = this.products();
        return products && { name: 'New products', slug: '', productCount: products.length, products };
    });
    readonly error = signal('');

    constructor() {
        this.load();
    }

    async load(): Promise<void> {
        this.error.set('');
        try {
            this.products.set(await this.catalog.products());
        } catch {
            this.error.set('Unable to load products. Please try again.');
        }
    }
}
