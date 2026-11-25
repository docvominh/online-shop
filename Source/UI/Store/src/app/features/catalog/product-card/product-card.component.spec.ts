import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ProductSummary } from '../catalog.models';
import { ProductCardComponent } from './product-card.component';

describe('ProductCardComponent', () => {
    const base: ProductSummary = { id: 'p1', friendlyUrl: 'fuse', name: 'Fuse', productImage: 'https://img/1.png', price: 1200, available: 3 };

    function render(product: ProductSummary): HTMLElement {
        TestBed.configureTestingModule({ imports: [ProductCardComponent], providers: [provideRouter([])] });
        const fixture = TestBed.createComponent(ProductCardComponent);
        fixture.componentRef.setInput('product', product);
        fixture.detectChanges();
        return fixture.nativeElement;
    }

    it('links to the product and shows the price', () => {
        const element = render(base);
        expect(element.querySelector('a[href="/product/fuse"]')).not.toBeNull();
        expect(element.querySelector('.product-card-price-main')?.textContent?.trim()).toBe('$1,200');
        expect(element.querySelector('.product-card-price-discount')).toBeNull();
    });

    it('strikes through the original price when discounted', () => {
        const element = render({ ...base, priceDiscounted: 999.5 });
        expect(element.querySelector('.product-card-price-discount')?.textContent?.trim()).toBe('$1,200');
        expect(element.querySelector('.product-card-price-main')?.textContent?.trim()).toBe('$999.50');
    });

    it('shows how many are in stock', () => {
        const element = render(base);
        expect(element.querySelector('.stock')?.textContent?.trim()).toBe('3 in stock');
    });

    it('shows out of stock when none are available', () => {
        const element = render({ ...base, available: 0 });
        expect(element.querySelector('.stock')?.textContent?.trim()).toBe('Out of stock');
    });
});
