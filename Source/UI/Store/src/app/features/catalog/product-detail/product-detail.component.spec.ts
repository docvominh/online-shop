import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Title } from '@angular/platform-browser';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { BehaviorSubject } from 'rxjs';
import { CART_STORAGE_KEY, CartService } from '../../../core/cart.service';
import { ProductDetailComponent } from './product-detail.component';
import { ProductDetail } from '../catalog.models';

describe('ProductDetailComponent', () => {
    let http: HttpTestingController;
    const params = new BehaviorSubject(convertToParamMap({ url: 'busbar' }));
    const product: ProductDetail = {
        id: 'p3',
        friendlyUrl: 'busbar',
        name: 'Busbar',
        productImage: 'x.png',
        descriptionHtml: '<h1>Specs</h1><script>alert(1)</script>',
        price: 50,
        priceDiscounted: 40,
        largeItem: false,
        tags: ['busbar'],
        draft: false,
        available: 5,
    };

    async function render(detail: ProductDetail = product) {
        TestBed.configureTestingModule({
            imports: [ProductDetailComponent],
            providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([]), { provide: ActivatedRoute, useValue: { paramMap: params } }],
        });
        http = TestBed.inject(HttpTestingController);
        const fixture = TestBed.createComponent(ProductDetailComponent);
        fixture.detectChanges();
        http.expectOne('/api/products/busbar').flush(detail);
        await fixture.whenStable();
        fixture.detectChanges();
        return { fixture, component: fixture.componentInstance, element: fixture.nativeElement as HTMLElement };
    }
    // A test may move to another product; start each one on the busbar.
    beforeEach(() => params.next(convertToParamMap({ url: 'busbar' })));
    afterEach(() => {
        http.verify();
        localStorage.removeItem(CART_STORAGE_KEY);
    });

    it('shows the product with discounted price and sanitised description', async () => {
        const { element } = await render();
        expect(element.querySelector('h1.product-name')?.textContent).toBe('Busbar');
        expect(element.querySelector('.price-original')?.textContent?.trim()).toBe('$50');
        expect(element.querySelector('.price')?.textContent?.trim()).toBe('$40');
        expect(element.querySelector('.description h1')?.textContent).toBe('Specs');
        expect(element.querySelector('.description script')).toBeNull();
        expect(TestBed.inject(Title).getTitle()).toBe('Busbar');
    });

    it('adds the chosen quantity to the cart', async () => {
        const { component, fixture, element } = await render();
        component.step(1);
        component.step(1);
        component.addToCart();
        fixture.detectChanges();
        expect(TestBed.inject(CartService).items()).toEqual([{ id: 'p3', quantity: 3 }]);
        expect(element.querySelector('[role="status"]')?.textContent).toContain('Added 3');
    });

    it('rejects an invalid quantity without touching the cart', async () => {
        const { component, fixture, element } = await render();
        for (const quantity of [0, 1001, 2.5]) {
            component.quantity.set(quantity);
            component.addToCart();
        }
        fixture.detectChanges();
        expect(TestBed.inject(CartService).count()).toBe(0);
        expect(element.querySelector('.help.is-danger')?.textContent).toContain('between 1 and 1000');
    });

    it('keeps the stepper within 0 and what is available', async () => {
        const { component } = await render();
        component.step(-5);
        expect(component.quantity()).toBe(0);
        component.quantity.set(5);
        component.step(1);
        expect(component.quantity()).toBe(5);
    });

    it('shows the stock and disables add to cart when out of stock', async () => {
        const { component, element } = await render({ ...product, available: 0 });
        const button = element.querySelector<HTMLButtonElement>('.add-to-cart')!;
        expect(element.querySelector('.stock')?.textContent?.trim()).toBe('Out of stock');
        expect(button.disabled).toBeTrue();
        expect(button.textContent).toContain('Out of stock');
        expect(element.querySelector<HTMLButtonElement>('.increase')!.disabled).toBeTrue();
        expect(element.querySelector<HTMLButtonElement>('.decrease')!.disabled).toBeTrue();

        component.addToCart();

        expect(TestBed.inject(CartService).items()).toEqual([]);
    });

    it('shows how many are in stock', async () => {
        const { element } = await render();
        expect(element.querySelector('.stock')?.textContent?.trim()).toBe('5 in stock');
        expect(element.querySelector<HTMLButtonElement>('.add-to-cart')!.disabled).toBeFalse();
    });

    it('rejects more than is available, counting what is already in the cart', async () => {
        localStorage.setItem(CART_STORAGE_KEY, JSON.stringify([{ id: 'p3', quantity: 3 }]));
        const { component, fixture, element } = await render();
        component.quantity.set(3);
        component.addToCart();
        fixture.detectChanges();
        expect(TestBed.inject(CartService).items()).toEqual([{ id: 'p3', quantity: 3 }]);
        expect(element.querySelector('.help.is-danger')?.textContent).toContain('Only 2 more available');
    });

    it('disables add to cart once the cart holds every available unit', async () => {
        localStorage.setItem(CART_STORAGE_KEY, JSON.stringify([{ id: 'p3', quantity: 5 }]));
        const { component, element } = await render();
        expect(component.maxAddable()).toBe(0);
        expect(element.querySelector<HTMLButtonElement>('.add-to-cart')!.disabled).toBeTrue();
        expect(element.textContent).toContain('All available units are already in your cart.');
    });

    it('shows not found for an unknown or unpublished product', async () => {
        TestBed.configureTestingModule({
            imports: [ProductDetailComponent],
            providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([]), { provide: ActivatedRoute, useValue: { paramMap: params } }],
        });
        http = TestBed.inject(HttpTestingController);
        const fixture = TestBed.createComponent(ProductDetailComponent);
        fixture.detectChanges();
        http.expectOne('/api/products/busbar').flush(null, { status: 404, statusText: 'Not Found' });
        await fixture.whenStable();
        fixture.detectChanges();
        expect((fixture.nativeElement as HTMLElement).querySelector('[role="alert"]')?.textContent).toContain('Product not found.');
    });

    it('lets customers buy a published product', async () => {
        const { component } = await render();
        expect(component.canBuy()).toBeTrue();
    });

    it("does not let an admin's draft preview be added to the cart", async () => {
        const { component } = await render({ ...product, draft: true });
        expect(component.canBuy()).toBeFalse();

        component.addToCart();

        expect(TestBed.inject(CartService).items()).toEqual([]);
        expect(component.message()).toBeNull();
    });

    it('shows a laptop specification table, and none for other products', async () => {
        const laptop: ProductDetail = {
            ...product,
            spec: {
                manufacturer: 'Apple',
                productLine: 'PowerBook',
                modelName: 'PowerBook G4 (Titanium)',
                releaseDate: '2001-01-09',
                discontinuedDate: '2002-11-06',
                processor: 'PowerPC G4 400 MHz',
                processorMaker: 'Motorola',
                architecture: 'PowerPC',
                cpuCores: 1,
                clockGhz: 0.4,
                screenInches: 15.2,
                resolutionWidth: 1152,
                resolutionHeight: 768,
                weightKg: 2.4,
                ramMb: 128,
                storageMb: 10240,
                storageType: 'Hdd',
                batteryHours: null,
                colors: ['Titanium'],
                features: ['Backlit', 'MagSafe'],
            },
            imageCreditHtml: '<p>Photo: <a href="https://commons.wikimedia.org/wiki/File:PowerBook_G4_Titanium.JPG">Tokumeigakarinoaoshima</a> · CC0</p>',
        };
        const { element } = await render(laptop);
        const table = element.querySelector('.specifications')!.textContent!;
        expect(table).toContain('BrandApple');
        expect(table).toContain('ModelPowerBook G4 (Titanium)');
        expect(table).toContain('January 2001 – November 2002');
        expect(table).toContain('PowerPC G4 400 MHz (Motorola, PowerPC, 1-core, 0.4 GHz)');
        expect(table).toContain('128 MB');
        expect(table).toContain('10 GB hard drive');
        expect(table).toContain('Backlit keyboard, MagSafe');
        expect(table).not.toContain('Battery');
        const credit = element.querySelector('.image-credit a') as HTMLAnchorElement;
        expect(credit.href).toBe('https://commons.wikimedia.org/wiki/File:PowerBook_G4_Titanium.JPG');
        expect(element.querySelector('.image-credit')!.textContent).toContain('CC0');
    });

    it('shows no specification table or photo credit for a product without them', async () => {
        const { element } = await render();
        expect(element.querySelector('.specifications')).toBeNull();
        expect(element.querySelector('.image-credit')).toBeNull();
    });

    describe('quantity box', () => {
        async function typeQuantity(fixture: ComponentFixture<ProductDetailComponent>, value: string) {
            const input = (fixture.nativeElement as HTMLElement).querySelector<HTMLInputElement>('.quantity input')!;
            input.value = value;
            input.dispatchEvent(new Event('input'));
            fixture.detectChanges();
            await fixture.whenStable();
            return input;
        }

        it('starts again at 1 on the next product', async () => {
            // Arrange
            const { fixture } = await render();
            await typeQuantity(fixture, '4');

            // Act
            params.next(convertToParamMap({ url: 'fuse-box' }));
            http.expectOne('/api/products/fuse-box').flush({ ...product, id: 'p4', friendlyUrl: 'fuse-box', name: 'Fuse box' });
            await fixture.whenStable();
            fixture.detectChanges();
            await fixture.whenStable();

            // Assert
            const input = (fixture.nativeElement as HTMLElement).querySelector<HTMLInputElement>('.quantity input')!;
            expect(input.value).toBe('1');
        });

        it('refuses a typed quantity above what is available', async () => {
            // Arrange
            const { fixture, element } = await render();
            await typeQuantity(fixture, '9');

            // Act
            element.querySelector<HTMLButtonElement>('.add-to-cart')!.click();
            fixture.detectChanges();

            // Assert
            expect(TestBed.inject(CartService).items()).toEqual([]);
            expect(element.querySelector('.help.is-danger')?.textContent).toContain('Only 5 more available');
        });
    });
});
