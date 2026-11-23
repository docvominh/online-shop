import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { AddressFormComponent } from './address-form.component';
import { emptyAddress } from './address.models';

describe('AddressFormComponent', () => {
    let http: HttpTestingController;
    const australia = { code: 'AU', name: 'Australia', phonePrefix: '+61', states: [{ code: 'VIC', name: 'Victoria' }] };
    const newZealand = { code: 'NZ', name: 'New Zealand', phonePrefix: '+64', states: [] };

    async function create() {
        TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
        http = TestBed.inject(HttpTestingController);
        const fixture = TestBed.createComponent(AddressFormComponent);
        const address = { ...emptyAddress(), state: 'VIC' };
        fixture.componentRef.setInput('address', address);
        http.expectOne('/api/countries').flush([australia, newZealand]);
        await fixture.whenStable();
        return { component: fixture.componentInstance, address };
    }
    afterEach(() => http.verify());

    it('loads the countries and selects the address country', async () => {
        const { component } = await create();
        expect(component.countries().map(country => country.code)).toEqual(['AU', 'NZ']);
        expect(component.selectedCountry?.phonePrefix).toBe('+61');
    });

    it('clears the state when the country changes', async () => {
        const { component, address } = await create();
        component.changeCountry('NZ');
        expect(address.country).toBe('NZ');
        expect(address.state).toBe('');
    });

    it('still works when the countries can not be loaded', async () => {
        TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
        http = TestBed.inject(HttpTestingController);
        const fixture = TestBed.createComponent(AddressFormComponent);
        fixture.componentRef.setInput('address', emptyAddress());
        http.expectOne('/api/countries').flush(null, { status: 500, statusText: 'Server Error' });
        await fixture.whenStable();
        expect(fixture.componentInstance.countries()).toEqual([]);
    });
});
