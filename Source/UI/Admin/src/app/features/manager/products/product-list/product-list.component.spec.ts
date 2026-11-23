import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { environment } from '../../../../../environments/environment';
import { ManagedProduct } from '../../manager.models';
import { ProductListComponent } from './product-list.component';

describe('ProductListComponent', () => {
    let http: HttpTestingController;
    const product = (friendlyUrl: string): ManagedProduct => ({ id: 'p1', friendlyUrl, name: 'Cable', productImage: '', price: 10, publish: true, tags: [] });

    async function render() {
        TestBed.configureTestingModule({ imports: [ProductListComponent], providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
        http = TestBed.inject(HttpTestingController);
        const fixture = TestBed.createComponent(ProductListComponent);
        http.expectOne('/api/manager/products').flush([product('cable')]);
        await fixture.whenStable();
        return fixture.componentInstance;
    }
    afterEach(() => http.verify());

    it("previews a product on the Store's product page", async () => {
        const component = await render();
        expect(component.previewUrl(component.table.rows()[0])).toBe(`${environment.storeUrl}/product/cable`);
    });

    it('escapes the friendly url', async () => {
        const component = await render();
        expect(component.previewUrl(product('a b/c'))).toBe(`${environment.storeUrl}/product/a%20b%2Fc`);
    });
});
