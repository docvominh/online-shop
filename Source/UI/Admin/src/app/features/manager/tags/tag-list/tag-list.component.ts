import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ManagedTag, SaveTagRequest } from '../../manager.models';
import { ManagerService } from '../../manager.service';
import { TableState } from '../../table-state';
import { TableControlsComponent } from '../../table-controls.component';
import { addressErrors } from '@shop/shared';

@Component({
    selector: 'app-tag-list',
    standalone: true,
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [FormsModule, TableControlsComponent],
    templateUrl: './tag-list.component.html',
})
export class TagListComponent {
    private readonly manager = inject(ManagerService);
    readonly table = new TableState<ManagedTag>(tag => [tag.name, tag.path, tag.description].join(' '));
    readonly error = signal('');
    // Null when the modal is closed; editing.id is null for a new tag.
    readonly editing = signal<{ id: string | null; tag: SaveTagRequest } | null>(null);
    readonly saving = signal(false);
    readonly fieldErrors = signal<Record<string, string>>({});

    constructor() {
        this.load();
    }

    open(tag?: ManagedTag): void {
        this.fieldErrors.set({});
        this.error.set('');
        this.editing.set({ id: tag?.id ?? null, tag: { name: tag?.name ?? '', path: tag?.path ?? '', description: tag?.description ?? '' } });
    }

    close(): void {
        this.editing.set(null);
    }

    async save(): Promise<void> {
        const editing = this.editing();
        if (!editing || this.saving()) return;
        this.saving.set(true);
        this.fieldErrors.set({});
        try {
            await this.manager.saveTag(editing.id, editing.tag);
            this.close();
            await this.load();
        } catch (error) {
            const { fields, general } = addressErrors(error);
            this.fieldErrors.set(fields);
            this.error.set(general.join(' ') || (Object.keys(fields).length ? '' : 'Unable to save the tag.'));
        } finally {
            this.saving.set(false);
        }
    }

    private async load(): Promise<void> {
        try {
            this.table.rows.set((await this.manager.tags()).sort((a, b) => a.name.localeCompare(b.name)));
        } catch {
            this.error.set('Unable to load tags.');
        }
    }
}
