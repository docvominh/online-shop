import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, output, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { AttachmentComponent, AttachmentFile } from '@pdminh/ui-kit';
import { errorMessage } from '@shop/shared';
import { ManagedFile } from '../../manager.models';
import { ManagerService } from '../../manager.service';

// Images and documents of the product being edited, on @pdminh/ui-kit's attachment panel. Copy a file's URL into the
// image field, or its Markdown into the description.
@Component({
    selector: 'app-attachments',
    standalone: true,
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [AttachmentComponent],
    template: `
        <ui-attachment
            label="Images"
            [files]="attachments()"
            accept="image/jpeg,image/png,image/gif,image/webp,application/pdf"
            [loading]="loading()"
            [uploading]="busy()"
            [errorMessage]="error()"
            [showCopyUrl]="true"
            [showCopyMarkdown]="true"
            [showCopyHtml]="false"
            (upload)="upload($event)"
            (remove)="remove($event)"
            (copied)="message.set('Copied to clipboard.')"
        />
        @if (message()) {
            <p class="help is-info" role="status">{{ message() }}</p>
        }
    `,
})
export class AttachmentsComponent implements OnInit {
    private readonly manager = inject(ManagerService);
    // Null while creating a product: uploads are linked when it is saved.
    readonly productId = input<string | null>(null);
    readonly filesChange = output<ManagedFile[]>();
    readonly files = signal<ManagedFile[]>([]);
    readonly attachments = computed<AttachmentFile[]>(() => this.files().map(file => ({ key: file.id, name: file.name, url: file.url, size: file.size })));
    readonly loading = signal(false);
    readonly busy = signal(false);
    readonly error = signal<string | null>(null);
    readonly message = signal('');

    async ngOnInit(): Promise<void> {
        const productId = this.productId();
        if (productId === null) return;
        this.loading.set(true);
        try {
            this.setFiles(await this.manager.files(productId));
        } catch {
            this.error.set('Unable to load the images.');
        } finally {
            this.loading.set(false);
        }
    }

    async upload(files: File[]): Promise<void> {
        if (!files.length || this.busy()) return;
        this.busy.set(true);
        this.error.set(null);
        this.message.set('');
        try {
            const uploaded = await this.manager.uploadFiles(this.productId(), files);
            this.setFiles([...this.files(), ...uploaded]);
            this.message.set(`Uploaded ${uploaded.map(file => file.name).join(', ')}`);
        } catch (error) {
            this.error.set(
                error instanceof HttpErrorResponse && error.status === 413
                    ? 'The files are too large (20 MB at most per upload).'
                    : errorMessage(error, 'Upload failed. Please try again.'),
            );
        } finally {
            this.busy.set(false);
        }
    }

    async remove(file: AttachmentFile): Promise<void> {
        if (!confirm(`Remove ${file.name}?`)) return;
        this.error.set(null);
        try {
            await this.manager.deleteFile(file.key);
            this.setFiles(this.files().filter(existing => existing.id !== file.key));
        } catch {
            this.error.set(`Unable to remove ${file.name}.`);
        }
    }

    private setFiles(files: ManagedFile[]): void {
        this.files.set(files);
        this.filesChange.emit(files);
    }
}
