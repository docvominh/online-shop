import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { HomeCategory, ProductSummary } from '../catalog.models';
import { CatalogService } from '../catalog.service';
import { CategorySectionComponent } from '../category-section/category-section.component';

// Results for the header search (/search?q=...).
@Component({
    selector: 'app-search',
    standalone: true,
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [RouterLink, CategorySectionComponent],
    template: `
        <div class="container is-max-widescreen search-page">
            @if (results(); as results) {
                @if (results.products.length) {
                    <app-category-section [category]="results" [headingLevel]="1" />
                } @else {
                    <p class="mt-5 search-inset">No products match “{{ query() }}”. Try fewer words, or <a routerLink="/">browse the categories</a>.</p>
                }
            } @else if (error()) {
                <div class="notification is-danger mt-4" role="alert">{{ error() }}</div>
            } @else if (query().length >= 2) {
                <p class="mt-4 search-inset">Searching...</p>
            } @else {
                <p class="mt-4 search-inset">Type at least 2 characters in the search box at the top.</p>
            }
        </div>
    `,
    styles: `
        .search-page {
            margin-top: 16px;
            margin-bottom: 16px;
        }
        // Lines up with the product grid below, which is inset by the column gap.
        .search-inset {
            margin-inline: var(--bulma-column-gap);
        }
    `,
})
export class SearchComponent {
    private readonly catalog = inject(CatalogService);
    readonly query = signal('');
    readonly products = signal<ProductSummary[] | null>(null);
    readonly error = signal('');
    // Shown with the category grid, under a heading that says what was searched.
    readonly results = computed<HomeCategory | null>(() => {
        const products = this.products();
        if (!products) return null;
        const count = products.length === 1 ? '1 result' : `${products.length} results`;
        return { name: `${count} for “${this.query()}”`, slug: '', productCount: products.length, products };
    });
    private request = 0;

    constructor() {
        inject(Title).setTitle('Search');
        inject(ActivatedRoute)
            .queryParamMap.pipe(takeUntilDestroyed())
            .subscribe(params => this.load(params.get('q')?.trim() ?? ''));
    }

    private async load(query: string): Promise<void> {
        const request = ++this.request;
        this.query.set(query);
        this.products.set(null);
        this.error.set('');
        if (query.length < 2) return;
        try {
            const products = await this.catalog.products({ search: query });
            if (request === this.request) this.products.set(products);
        } catch {
            if (request === this.request) this.error.set('Unable to search right now. Please try again.');
        }
    }
}
