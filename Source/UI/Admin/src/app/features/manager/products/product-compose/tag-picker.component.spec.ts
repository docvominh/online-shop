import { TestBed } from '@angular/core/testing';
import { TagPickerComponent } from './tag-picker.component';

describe('TagPickerComponent', () => {
    function create(selected: string[]) {
        const fixture = TestBed.createComponent(TagPickerComponent);
        fixture.componentRef.setInput('tags', [
            { id: 't1', name: 'Battery' },
            { id: 't2', name: 'Inverter' },
        ]);
        fixture.componentRef.setInput('selected', selected);
        return fixture.componentInstance;
    }

    it('adds a tag once', () => {
        const picker = create(['t1']);
        picker.add('t2');
        picker.add('t2');
        expect(picker.selected()).toEqual(['t1', 't2']);
        expect(picker.selectedTags().map(tag => tag.name)).toEqual(['Battery', 'Inverter']);
    });

    it('removes a selected tag', () => {
        const picker = create(['t1', 't2']);
        picker.remove('t1');
        expect(picker.selected()).toEqual(['t2']);
    });

    it('ignores selected ids that are not known tags', () => {
        expect(create(['t99']).selectedTags()).toEqual([]);
    });
});
