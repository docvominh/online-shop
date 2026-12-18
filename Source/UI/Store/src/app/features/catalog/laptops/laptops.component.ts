import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Params, Router, RouterLink } from '@angular/router';
import { LaptopFeature, LaptopPage } from '../catalog.models';
import { CatalogService } from '../catalog.service';
import { ProductCardComponent } from '../product-card/product-card.component';
import { ARCHITECTURE_NAMES, FEATURE_NAMES, LINE_NAMES, formatSize } from './laptop-format';

// Filters that take several values, sent as repeated query parameters (?lines=MacBookAir&lines=MacBookPro).
type ListFilter = 'makers' | 'lines' | 'chipMakers' | 'architectures' | 'features';

// The laptop finder (/laptops). Every filter lives in the query string, which goes to the Api as it is, so a filtered
// page can be bookmarked or shared.
@Component({
    selector: 'app-laptops',
    standalone: true,
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [RouterLink, ProductCardComponent],
    templateUrl: './laptops.component.html',
    styleUrl: './laptops.component.scss',
})
export class LaptopsComponent {
    private readonly catalog = inject(CatalogService);
    private readonly router = inject(Router);
    private readonly route = inject(ActivatedRoute);
    readonly lineNames: Record<string, string> = LINE_NAMES;
    readonly architectureNames = ARCHITECTURE_NAMES;
    readonly featureNames = FEATURE_NAMES;
    readonly features = Object.keys(FEATURE_NAMES) as LaptopFeature[];
    readonly sorts = [
        { value: 'Newest', label: 'Newest' },
        { value: 'Oldest', label: 'Oldest' },
        { value: 'PriceAsc', label: 'Price: low to high' },
        { value: 'PriceDesc', label: 'Price: high to low' },
        { value: 'Lightest', label: 'Lightest' },
        { value: 'LargestScreen', label: 'Largest screen' },
        { value: 'MostRam', label: 'Most memory' },
    ];
    readonly weights = [1, 1.3, 1.5, 2, 3];
    readonly memory = [8, 16, 24, 32];
    readonly formatSize = formatSize;
    readonly query = signal<Params>({});
    readonly result = signal<LaptopPage | null>(null);
    readonly error = signal('');
    readonly pages = computed(() => {
        const result = this.result();
        return result ? Math.max(1, Math.ceil(result.total / result.pageSize)) : 1;
    });
    private request = 0;

    constructor() {
        inject(Title).setTitle('Laptops');
        this.route.queryParams.pipe(takeUntilDestroyed()).subscribe(params => this.load(params));
    }

    values(key: ListFilter): string[] {
        const value = this.query()[key];
        return value === undefined ? [] : ([] as string[]).concat(value);
    }

    value(key: string): string {
        return this.query()[key] ?? '';
    }

    // Adds or removes one value of a list filter.
    toggle(key: ListFilter, value: string): void {
        const values = this.values(key);
        this.set(key, values.includes(value) ? values.filter(v => v !== value) : [...values, value]);
    }

    // A changed filter starts again from the first page; an empty one is left out of the URL.
    set(key: string, value: string | string[] | boolean | null): void {
        const empty = value === null || value === '' || value === false || (Array.isArray(value) && !value.length);
        this.navigate({ ...this.query(), [key]: empty ? undefined : value, page: undefined });
    }

    goTo(page: number): void {
        this.navigate({ ...this.query(), page: page === 1 ? undefined : page });
    }

    clear(): void {
        this.navigate({});
    }

    private navigate(queryParams: Params): void {
        this.router.navigate([], { relativeTo: this.route, queryParams });
    }

    private async load(params: Params): Promise<void> {
        const request = ++this.request;
        this.query.set(params);
        this.error.set('');
        try {
            const page = await this.catalog.laptops(params);
            if (request === this.request) this.result.set(page);
        } catch {
            if (request === this.request) this.error.set('Unable to load laptops. Please try again.');
        }
    }
}
