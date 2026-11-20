import { computed, signal } from '@angular/core';

// 0 shows every row.
export const PAGE_SIZES = [10, 25, 50, 0];

// Client-side search and paging for the manager tables.
export class TableState<T> {
    readonly rows = signal<T[]>([]);
    readonly search = signal('');
    readonly pageSize = signal(25);
    readonly page = signal(0);

    readonly filtered = computed(() => {
        const query = this.search().trim().toLowerCase();
        return query ? this.rows().filter(row => this.text(row).toLowerCase().includes(query)) : this.rows();
    });
    readonly pageCount = computed(() => (this.pageSize() ? Math.max(1, Math.ceil(this.filtered().length / this.pageSize())) : 1));
    readonly visible = computed(() => {
        const size = this.pageSize();
        const start = Math.min(this.page(), this.pageCount() - 1) * size;
        return size ? this.filtered().slice(start, start + size) : this.filtered();
    });

    // `text` returns everything the search box should match for a row.
    constructor(private readonly text: (row: T) => string) {}

    setSearch(search: string): void {
        this.search.set(search);
        this.page.set(0);
    }

    setPageSize(size: number): void {
        this.pageSize.set(size);
        this.page.set(0);
    }

    goTo(page: number): void {
        this.page.set(Math.max(0, Math.min(page, this.pageCount() - 1)));
    }
}
