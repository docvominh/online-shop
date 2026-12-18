import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ActivatedRoute, Router, convertToParamMap, provideRouter } from '@angular/router';
import { ProductComposeComponent } from './product-compose.component';
import { LaptopSpecComponent } from './laptop-spec.component';
import { LaptopSpecForm, ProductForm } from '../../manager.models';

describe('ProductComposeComponent', () => {
    let http: HttpTestingController;
    const saved: ProductForm = {
        id: 'p3',
        name: 'Busbar',
        friendlyUrl: 'busbar',
        productImage: 'https://img/busbar.png',
        description: '**Heavy**',
        productSize: 'Large',
        price: 120,
        priceDiscounted: null,
        pricePartner: 90,
        publish: true,
        tagIds: ['t1'],
    };

    const images = [{ id: 'f1', name: 'busbar.png', url: '/devstoreaccount1/product/a/busbar.png', size: 10 }];

    async function render(id: string | null) {
        TestBed.configureTestingModule({
            imports: [ProductComposeComponent],
            providers: [
                provideHttpClient(),
                provideHttpClientTesting(),
                provideRouter([]),
                { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap(id ? { id } : {}) } } },
            ],
        });
        http = TestBed.inject(HttpTestingController);
        const navigate = spyOn(TestBed.inject(Router), 'navigateByUrl').and.resolveTo(true);
        const fixture = TestBed.createComponent(ProductComposeComponent);
        fixture.detectChanges();
        http.expectOne('/api/manager/tags').flush([{ id: 't1', name: 'Battery' }]);
        // A copy, so a test that edits the product can't change it for the next one.
        if (id) http.expectOne(`/api/manager/products/${id}`).flush(structuredClone(saved));
        await fixture.whenStable();
        fixture.detectChanges();
        // The attachment panel loads an existing product's files.
        if (id) http.expectOne(request => request.url === '/api/manager/files' && request.params.get('productId') === id).flush(images);
        await fixture.whenStable();
        fixture.detectChanges();
        return { component: fixture.componentInstance, navigate, fixture };
    }
    const laptop: LaptopSpecForm = {
        manufacturerId: 'm1',
        processorId: 'c1',
        productLine: 'MacBookAir',
        modelName: 'MacBook Air (M1, 2020)',
        releaseDate: '2020-11-17',
        discontinuedDate: '',
        screenInches: 13.3,
        resolutionWidth: 2560,
        resolutionHeight: 1600,
        weightKg: 1.29,
        ramMb: 8192,
        storageMb: 262144,
        storageType: 'Ssd',
        batteryHours: null,
        colors: ['Gold'],
        features: ['TouchId'],
    };
    const lookups = () => {
        http.expectOne('/api/manager/manufacturers').flush([{ id: 'm1', name: 'Apple' }]);
        http.expectOne('/api/manager/processors').flush([{ id: 'c1', name: 'Apple M1 (8-core)', manufacturer: 'Apple', architecture: 'Arm64' }]);
    };
    // The laptop box, as the admin ticks it; the change event is what refreshes the OnPush page.
    const tickLaptop = (fixture: ComponentFixture<ProductComposeComponent>, checked: boolean) => {
        const box = (fixture.nativeElement as HTMLElement).querySelector<HTMLInputElement>('input[name="isLaptop"]')!;
        box.checked = checked;
        box.dispatchEvent(new Event('change'));
        fixture.detectChanges();
    };
    afterEach(() => http.verify());

    it('creates a product with size, prices and tags', async () => {
        const { component, navigate } = await render(null);
        component.product = { ...saved, id: undefined };

        const saving = component.save();
        const request = http.expectOne('/api/manager/products');
        expect(request.request.method).toBe('POST');
        expect(request.request.body).toEqual(jasmine.objectContaining({ productSize: 'Large', price: 120, pricePartner: 90, selectedTagIds: ['t1'] }));
        expect('tagIds' in request.request.body).toBeFalse();
        expect(request.request.body.fileIds).toEqual([]);
        request.flush(saved);
        await saving;
        expect(navigate).toHaveBeenCalledWith('/products');
    });

    it('links images uploaded while creating, and fills an empty image field with the first one', async () => {
        const { component } = await render(null);
        component.product = { ...saved, id: undefined, productImage: '' };

        component.attachmentsChanged([{ id: 'f9', name: 'spec.pdf', url: '/x/spec.pdf', size: 1 }, ...images]);

        expect(component.product.productImage).toBe('/devstoreaccount1/product/a/busbar.png');
        const saving = component.save();
        const request = http.expectOne('/api/manager/products');
        expect(request.request.body.fileIds).toEqual(['f9', 'f1']);
        request.flush(saved);
        await saving;
    });

    it('keeps an image already chosen', async () => {
        const { component } = await render('p3');
        component.attachmentsChanged(images);
        expect(component.product.productImage).toBe(saved.productImage);
    });

    it('updates the product being edited', async () => {
        const { component } = await render('p3');
        expect(component.product).toEqual(saved);
        const saving = component.save();
        const request = http.expectOne('/api/manager/products/p3');
        expect(request.request.method).toBe('PUT');
        expect('fileIds' in request.request.body).toBeFalse();
        request.flush(saved);
        await saving;
    });

    it('maps price errors from the Api onto the field', async () => {
        const { component } = await render('p3');
        const saving = component.save();
        http.expectOne('/api/manager/products/p3').flush(
            { errors: { Price: ['The field Price must be between 0 and 1000000.'] } },
            { status: 400, statusText: 'Bad Request' },
        );
        await saving;
        expect(component.fieldErrors()['price']).toContain('between 0 and 1000000');
        expect(component.error()).toBe('Please check the highlighted fields.');
    });

    it('shows a general error when saving fails for another reason', async () => {
        const { component } = await render('p3');
        const saving = component.save();
        http.expectOne('/api/manager/products/p3').flush(null, { status: 500, statusText: 'Server Error' });
        await saving;
        expect(component.error()).toBe('Unable to save the product.');
    });

    it('shows an error when the product cannot be loaded', async () => {
        TestBed.configureTestingModule({
            imports: [ProductComposeComponent],
            providers: [
                provideHttpClient(),
                provideHttpClientTesting(),
                provideRouter([]),
                { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({ id: '404' }) } } },
            ],
        });
        http = TestBed.inject(HttpTestingController);
        const fixture = TestBed.createComponent(ProductComposeComponent);
        fixture.detectChanges();
        http.expectOne('/api/manager/tags').flush([]);
        http.expectOne('/api/manager/products/404').flush(null, { status: 404, statusText: 'Not Found' });
        await fixture.whenStable();
        expect(fixture.componentInstance.loaded()).toBeFalse();
        expect(fixture.componentInstance.error()).toBe('Unable to load the product.');
    });

    it('adds a laptop section that loads its choices, and sends the spec with empty values as null', async () => {
        const { component, fixture } = await render(null);
        component.product = { ...saved, id: undefined };

        tickLaptop(fixture, true);
        lookups();
        await fixture.whenStable();
        fixture.detectChanges();
        Object.assign(component.product.spec!, laptop);

        const saving = component.save();
        const request = http.expectOne('/api/manager/products');
        expect(request.request.body.spec).toEqual({ ...laptop, discontinuedDate: null, batteryHours: null });
        request.flush(saved);
        await saving;
        expect((fixture.nativeElement as HTMLElement).textContent).toContain('Apple M1 (8-core) (Apple)');
    });

    it('saves a laptop as an ordinary product once the laptop box is unticked', async () => {
        const { component, fixture } = await render('p3');
        tickLaptop(fixture, true);
        lookups();

        tickLaptop(fixture, false);

        const saving = component.save();
        const request = http.expectOne('/api/manager/products/p3');
        expect(request.request.body.spec).toBeNull();
        request.flush(saved);
        await saving;
    });

    it('parses comma-separated colours and toggles features', async () => {
        const { component, fixture } = await render(null);
        tickLaptop(fixture, true);
        lookups();
        const section = fixture.debugElement.query(debug => debug.name === 'app-laptop-spec').componentInstance as LaptopSpecComponent;

        section.setColors(' Silver, , Space Gray,');
        section.toggleFeature('TouchBar');
        section.toggleFeature('TouchBar');
        section.toggleFeature('Retina');

        expect(component.product.spec!.colors).toEqual(['Silver', 'Space Gray']);
        expect(section.colorsText).toBe(' Silver, , Space Gray,');
        expect(component.product.spec!.features).toEqual(['Retina']);
    });

    it('says so when the laptop choices cannot be loaded', async () => {
        const { fixture } = await render(null);
        tickLaptop(fixture, true);
        http.expectOne('/api/manager/manufacturers').flush(null, { status: 500, statusText: 'Server error' });
        http.expectOne('/api/manager/processors').flush([]);
        await fixture.whenStable();
        fixture.detectChanges();
        expect((fixture.nativeElement as HTMLElement).textContent).toContain('Unable to load manufacturers and processors.');
    });

    it('sends the image credit with the product', async () => {
        const { component } = await render(null);
        component.product = { ...saved, id: undefined, imageCredit: 'Photo: [Jane](https://commons.wikimedia.org/wiki/File:X.jpg) · CC0' };

        const saving = component.save();
        const request = http.expectOne('/api/manager/products');
        expect(request.request.body.imageCredit).toBe('Photo: [Jane](https://commons.wikimedia.org/wiki/File:X.jpg) · CC0');
        request.flush(saved);
        await saving;
    });

    it('offers the Dell and Lenovo product lines and the newer features in the laptop section', async () => {
        const { fixture } = await render(null);
        tickLaptop(fixture, true);
        lookups();
        await fixture.whenStable();
        fixture.detectChanges();

        const text = (fixture.nativeElement as HTMLElement).textContent!;
        expect(Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('#productLine option')).map(o => o.textContent!.trim())).toEqual(
            jasmine.arrayContaining(['XPS', 'ThinkPad', 'Legion']),
        );
        expect(text).toContain('Fingerprint reader');
        expect(text).toContain('OLED');
    });
});
