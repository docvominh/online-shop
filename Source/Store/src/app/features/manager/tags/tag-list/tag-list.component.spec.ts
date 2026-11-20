import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TagListComponent } from './tag-list.component';

describe('TagListComponent', () => {
    let http: HttpTestingController;
    const battery = { id: 't2', name: 'battery', path: 'battery', description: 'Storage' };

    async function render() {
        TestBed.configureTestingModule({ imports: [TagListComponent], providers: [provideHttpClient(), provideHttpClientTesting()] });
        http = TestBed.inject(HttpTestingController);
        const fixture = TestBed.createComponent(TagListComponent);
        fixture.detectChanges();
        http.expectOne('/api/manager/tags').flush([{ id: 't1', name: 'Inverter' }, battery]);
        await fixture.whenStable();
        return fixture.componentInstance;
    }
    afterEach(() => http.verify());

    it('lists tags by name', async () => {
        const component = await render();
        expect(component.table.rows().map(tag => tag.name)).toEqual(['battery', 'Inverter']);
    });

    it('creates a new tag and reloads the list', async () => {
        const component = await render();
        component.open();
        component.editing()!.tag.name = 'Cable';

        const saving = component.save();
        const request = http.expectOne('/api/manager/tags');
        expect(request.request.method).toBe('POST');
        expect(request.request.body).toEqual({ name: 'Cable', path: '', description: '' });
        request.flush(null);
        await new Promise(resolve => setTimeout(resolve));
        http.expectOne('/api/manager/tags').flush([]);
        await saving;
        expect(component.editing()).toBeNull();
    });

    it('updates the tag being edited', async () => {
        const component = await render();
        component.open(battery);
        expect(component.editing()).toEqual({ id: 't2', tag: { name: 'battery', path: 'battery', description: 'Storage' } });

        const saving = component.save();
        const request = http.expectOne('/api/manager/tags/t2');
        expect(request.request.method).toBe('PUT');
        request.flush(null);
        await new Promise(resolve => setTimeout(resolve));
        http.expectOne('/api/manager/tags').flush([battery]);
        await saving;
    });

    it('keeps the modal open with the error when the name is rejected', async () => {
        const component = await render();
        component.open();
        const saving = component.save();
        http.expectOne('/api/manager/tags').flush({ errors: { Name: ['The Name field is required.'] } }, { status: 400, statusText: 'Bad Request' });
        await saving;
        expect(component.editing()).not.toBeNull();
        expect(component.fieldErrors()).toEqual({ name: 'The Name field is required.' });
    });
});
