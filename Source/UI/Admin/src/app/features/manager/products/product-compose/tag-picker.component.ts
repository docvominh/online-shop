import { ChangeDetectionStrategy, Component, computed, input, model } from '@angular/core';
import { ManagedTag } from '../../manager.models';

// Click a tag under "All Tag" to select it; × removes it again.
@Component({
    selector: 'app-tag-picker',
    standalone: true,
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `
        <div class="field">
            <label class="label">All Tag</label>
            <div class="tags">
                @for (tag of tags(); track tag.id) {
                    <span class="tag is-success is-light" role="button" (click)="add(tag.id)">{{ tag.name }}</span>
                }
            </div>
        </div>
        <div class="field">
            <label class="label required">Selected Tag</label>
            <div class="tags">
                @for (tag of selectedTags(); track tag.id) {
                    <span class="tag is-success is-light">
                        {{ tag.name }}
                        <button type="button" class="delete is-small" [attr.aria-label]="'Remove ' + tag.name" (click)="remove(tag.id)"></button>
                    </span>
                }
            </div>
            @if (error()) {
                <p class="help is-danger">{{ error() }}</p>
            }
        </div>
    `,
})
export class TagPickerComponent {
    readonly tags = input<ManagedTag[]>([]);
    readonly selected = model<string[]>([]);
    readonly error = input('');
    readonly selectedTags = computed(() => this.selected().flatMap(id => this.tags().filter(tag => tag.id === id)));

    add(id: string): void {
        if (!this.selected().includes(id)) this.selected.set([...this.selected(), id]);
    }

    remove(id: string): void {
        this.selected.set(this.selected().filter(selected => selected !== id));
    }
}
