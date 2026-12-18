import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { ManagedFile, ManagedTag, ProductForm, ProductSize } from '../../manager.models';
import { ManagerService } from '../../manager.service';
import { TagPickerComponent } from './tag-picker.component';
import { MarkdownEditorComponent } from './markdown-editor.component';
import { AttachmentsComponent } from './attachments.component';
import { LaptopSpecComponent, newLaptopSpec } from './laptop-spec.component';
import { addressErrors } from '@shop/shared';

const LIST_URL = '/products';

@Component({
    selector: 'app-product-compose',
    standalone: true,
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [FormsModule, TagPickerComponent, MarkdownEditorComponent, AttachmentsComponent, LaptopSpecComponent],
    templateUrl: './product-compose.component.html',
    styleUrls: ['./product-compose.component.scss'],
})
export class ProductComposeComponent {
    private readonly manager = inject(ManagerService);
    private readonly router = inject(Router);
    // Null when composing a new product.
    readonly id = inject(ActivatedRoute).snapshot.paramMap.get('id');
    readonly sizes: ProductSize[] = ['Small', 'Medium', 'Large'];
    readonly tags = signal<ManagedTag[]>([]);
    readonly loaded = signal(false);
    readonly saving = signal(false);
    readonly error = signal('');
    readonly fieldErrors = signal<Record<string, string>>({});
    product: ProductForm = {
        name: '',
        friendlyUrl: '',
        productImage: '',
        shortDescription: '',
        description: '',
        productSize: 'Small',
        price: null,
        priceDiscounted: null,
        pricePartner: null,
        publish: false,
        tagIds: [],
        spec: null,
        imageCredit: null,
    };
    // Uploaded while creating; sent with the save so they are linked to the new product.
    fileIds: string[] = [];

    constructor() {
        this.load();
    }

    async save(): Promise<void> {
        if (this.saving()) return;
        if (!this.product.tagIds.length) {
            this.fieldErrors.set({ selectedTagIds: 'Tag is required' });
            return;
        }
        this.saving.set(true);
        this.error.set('');
        this.fieldErrors.set({});
        try {
            const { id: _id, tagIds, spec, ...product } = this.product;
            // An existing product's uploads are linked as they happen.
            const links = this.id === null ? { fileIds: this.fileIds } : {};
            // Cleared date and number inputs come back as '' or null; the Api wants null.
            const laptop = spec ? { ...spec, discontinuedDate: spec.discontinuedDate || null, batteryHours: spec.batteryHours || null } : null;
            await this.manager.saveProduct(this.id, { ...product, spec: laptop, selectedTagIds: tagIds, ...links });
            await this.router.navigateByUrl(LIST_URL);
        } catch (error) {
            const { fields, general } = addressErrors(error);
            this.fieldErrors.set(fields);
            this.error.set(general.join(' ') || (Object.keys(fields).length ? 'Please check the highlighted fields.' : 'Unable to save the product.'));
        } finally {
            this.saving.set(false);
        }
    }

    // The first image uploaded fills an empty image field; any file's URL can still be pasted there.
    attachmentsChanged(files: ManagedFile[]): void {
        this.fileIds = files.map(file => file.id);
        const image = files.find(file => !file.name.toLowerCase().endsWith('.pdf'));
        if (!this.product.productImage && image) this.product.productImage = image.url;
    }

    // A laptop gets a specification section; unticking it saves the product without one.
    setLaptop(laptop: boolean): void {
        this.product.spec = laptop ? newLaptopSpec() : null;
    }

    cancel(): void {
        if (confirm('Cancel compose product, all data will be lost')) this.router.navigateByUrl(LIST_URL);
    }

    private async load(): Promise<void> {
        try {
            const [tags, product] = await Promise.all([this.manager.tags(), this.id === null ? null : this.manager.product(this.id)]);
            this.tags.set(tags);
            if (product) this.product = product;
            this.loaded.set(true);
        } catch {
            this.error.set('Unable to load the product.');
        }
    }
}
