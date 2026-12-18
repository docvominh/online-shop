import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { HomeCategory } from '../catalog.models';
import { CatalogService } from '../catalog.service';
import { CategorySectionComponent } from '../category-section/category-section.component';
import { CATEGORIES } from '../../../shared/categories';

@Component({
    selector: 'app-category',
    standalone: true,
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [RouterLink, CategorySectionComponent],
    template: `
        <div class="container is-max-widescreen home">
            @if (category(); as category) {
                <app-category-section [category]="category" [headingLevel]="1" />
            } @else if (error()) {
                <div class="notification is-danger mt-4" role="alert">
                    {{ error() }}
                    <a class="button is-small ml-2" routerLink="/">Back to home</a>
                </div>
            } @else {
                <p class="mt-4">Loading...</p>
            }
        </div>
    `,
    styles: '.home { margin-top: 16px; margin-bottom: 16px;}',
})
export class CategoryComponent {
    private readonly catalog = inject(CatalogService);
    private readonly title = inject(Title);
    readonly category = signal<HomeCategory | null>(null);
    readonly error = signal('');
    private request = 0;

    constructor() {
        // The navbar links between categories reuse this component.
        inject(ActivatedRoute)
            .paramMap.pipe(takeUntilDestroyed())
            .subscribe(params => this.load(params.get('slug')!));
    }

    private async load(slug: string): Promise<void> {
        const request = ++this.request;
        this.category.set(null);
        this.error.set('');
        try {
            const products = await this.catalog.products({ tag: slug });
            if (request !== this.request) return;
            const name = CATEGORIES.find(category => category.slug === slug)?.name ?? slug;
            this.category.set({ name, slug, productCount: products.length, products });
            this.title.setTitle(name);
        } catch {
            if (request !== this.request) return;
            this.error.set('Unable to load products. Please try again.');
        }
    }
}
