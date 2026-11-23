import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { ManagedFile } from '../../manager.models';
import { ManagerService } from '../../manager.service';
import { AttachmentsComponent } from './attachments.component';

describe('AttachmentsComponent', () => {
    const busbar: ManagedFile = { id: 'f1', name: 'busbar.png', url: '/devstoreaccount1/product/a/busbar.png', size: 10 };
    let manager: jasmine.SpyObj<ManagerService>;

    async function create(productId: string | null) {
        manager = jasmine.createSpyObj<ManagerService>('ManagerService', ['files', 'uploadFiles', 'deleteFile']);
        manager.files.and.resolveTo([busbar]);
        TestBed.configureTestingModule({ imports: [AttachmentsComponent], providers: [{ provide: ManagerService, useValue: manager }] });
        const fixture = TestBed.createComponent(AttachmentsComponent);
        fixture.componentRef.setInput('productId', productId);
        const changes: ManagedFile[][] = [];
        fixture.componentInstance.filesChange.subscribe(files => changes.push(files));
        fixture.detectChanges();
        await fixture.whenStable();
        return { component: fixture.componentInstance, changes };
    }

    it("loads an existing product's files for the panel", async () => {
        const { component, changes } = await create('p3');
        expect(manager.files).toHaveBeenCalledWith('p3');
        expect(component.attachments()).toEqual([{ key: 'f1', name: 'busbar.png', url: busbar.url, size: 10 }]);
        expect(changes).toEqual([[busbar]]);
    });

    it('loads nothing while the product is being created', async () => {
        const { component } = await create(null);
        expect(manager.files).not.toHaveBeenCalled();
        expect(component.files()).toEqual([]);
    });

    it('uploads files and adds them to the list', async () => {
        const { component, changes } = await create(null);
        const fuse: ManagedFile = { id: 'f2', name: 'fuse.png', url: '/x/fuse.png', size: 5 };
        manager.uploadFiles.and.resolveTo([fuse]);
        const file = new File(['x'], 'fuse.png', { type: 'image/png' });

        await component.upload([file]);

        expect(manager.uploadFiles).toHaveBeenCalledWith(null, [file]);
        expect(component.files()).toEqual([fuse]);
        expect(changes.at(-1)).toEqual([fuse]);
        expect(component.message()).toBe('Uploaded fuse.png');
    });

    it("shows the Api's reason when an upload is refused", async () => {
        const { component } = await create('p3');
        manager.uploadFiles.and.rejectWith(
            new HttpErrorResponse({ status: 400, error: { errors: { files: ['logo.svg is not an image (JPEG, PNG, GIF, WebP) or PDF.'] } } }),
        );

        await component.upload([new File(['x'], 'logo.svg')]);

        expect(component.error()).toBe('logo.svg is not an image (JPEG, PNG, GIF, WebP) or PDF.');
        expect(component.files()).toEqual([busbar]);
    });

    it('says when the upload is too large', async () => {
        const { component } = await create('p3');
        manager.uploadFiles.and.rejectWith(new HttpErrorResponse({ status: 413 }));

        await component.upload([new File(['x'], 'huge.png')]);

        expect(component.error()).toBe('The files are too large (20 MB at most per upload).');
    });

    it('removes a file once confirmed', async () => {
        const { component } = await create('p3');
        spyOn(window, 'confirm').and.returnValue(true);
        manager.deleteFile.and.resolveTo();

        await component.remove(component.attachments()[0]);

        expect(manager.deleteFile).toHaveBeenCalledWith('f1');
        expect(component.files()).toEqual([]);
    });

    it('keeps the file when removing is cancelled', async () => {
        const { component } = await create('p3');
        spyOn(window, 'confirm').and.returnValue(false);

        await component.remove(component.attachments()[0]);

        expect(manager.deleteFile).not.toHaveBeenCalled();
        expect(component.files()).toEqual([busbar]);
    });
});
