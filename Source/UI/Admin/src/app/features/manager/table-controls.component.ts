import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { PAGE_SIZES, TableState } from './table-state';

// Search box, page size and pager for a TableState.
@Component({
    selector: 'app-table-controls',
    standalone: true,
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `
        <div class="level is-mobile">
            <div class="level-left">
                <input
                    class="input"
                    type="search"
                    placeholder="Search"
                    aria-label="Search"
                    [value]="state().search()"
                    (input)="state().setSearch($any($event.target).value)"
                />
            </div>
            <div class="level-right">
                <div class="select">
                    <select aria-label="Rows per page" [value]="state().pageSize()" (change)="state().setPageSize(+$any($event.target).value)">
                        @for (size of pageSizes; track size) {
                            <option [value]="size">{{ size || 'All' }}</option>
                        }
                    </select>
                </div>
                <button type="button" class="button ml-2" [disabled]="state().page() === 0" (click)="state().goTo(state().page() - 1)">Previous</button>
                <span class="mx-2">{{ state().page() + 1 }} / {{ state().pageCount() }}</span>
                <button type="button" class="button" [disabled]="state().page() + 1 >= state().pageCount()" (click)="state().goTo(state().page() + 1)">
                    Next
                </button>
            </div>
        </div>
    `,
})
export class TableControlsComponent {
    readonly state = input.required<TableState<any>>();
    readonly pageSizes = PAGE_SIZES;
}
