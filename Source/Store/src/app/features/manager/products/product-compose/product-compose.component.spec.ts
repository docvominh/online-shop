import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ActivatedRoute, Router, convertToParamMap, provideRouter } from '@angular/router';
import { ProductComposeComponent } from './product-compose.component';
import { ProductForm } from '../../manager.models';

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
        if (id) http.expectOne(`/api/manager/products/${id}`).flush(saved);
        await fixture.whenStable();
        fixture.detectChanges();
        return { component: fixture.componentInstance, navigate };
    }
    afterEach(() => http.verify());

    it('creates a product with size, prices and tags', async () => {
        const { component, navigate } = await render(null);
        component.product = { ...saved, id: undefined };

        const saving = component.save();
        const request = http.expectOne('/api/manager/products');
        expect(request.request.method).toBe('POST');
        expect(request.request.body).toEqual(jasmine.objectContaining({ productSize: 'Large', price: 120, pricePartner: 90, selectedTagIds: ['t1'] }));
        expect('tagIds' in request.request.body).toBeFalse();
        expect('fileIds' in request.request.body).toBeFalse();
        request.flush(saved);
        await saving;
        expect(navigate).toHaveBeenCalledWith('/manager/products');
    });

    it('updates the product being edited', async () => {
        const { component } = await render('p3');
        expect(component.product).toEqual(saved);
        const saving = component.save();
        const request = http.expectOne('/api/manager/products/p3');
        expect(request.request.method).toBe('PUT');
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
});
