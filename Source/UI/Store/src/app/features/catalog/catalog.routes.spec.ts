import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from '../../app.routes';
import { LaptopsComponent } from './laptops/laptops.component';
import { HomeComponent } from './home/home.component';

describe('catalog routes', () => {
    beforeEach(() => {
        TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter(routes)] });
    });

    it('opens the laptop finder at /laptops', async () => {
        const harness = await RouterTestingHarness.create();
        expect(await harness.navigateByUrl('/laptops', LaptopsComponent)).toBeInstanceOf(LaptopsComponent);
    });

    it('sends /laptop to /laptops, keeping the filters', async () => {
        const harness = await RouterTestingHarness.create();
        await harness.navigateByUrl('/laptop?lines=MacBookAir', LaptopsComponent);
        expect(TestBed.inject(Router).url).toBe('/laptops?lines=MacBookAir');
    });

    it('still sends an unknown path home', async () => {
        const harness = await RouterTestingHarness.create();
        await harness.navigateByUrl('/no-such-page', HomeComponent);
        expect(TestBed.inject(Router).url).toBe('/');
    });
});
