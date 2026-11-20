import { TestBed } from '@angular/core/testing';
import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../environments/environment';
import { apiBaseUrlInterceptor, apiUrl, resolveApiRequest } from './api-url';

describe('apiBaseUrlInterceptor', () => {
    const original = environment.apiBaseUrl;
    let http: HttpTestingController;
    let client: HttpClient;

    beforeEach(() => {
        TestBed.configureTestingModule({ providers: [provideHttpClient(withInterceptors([apiBaseUrlInterceptor])), provideHttpClientTesting()] });
        http = TestBed.inject(HttpTestingController);
        client = TestBed.inject(HttpClient);
    });
    afterEach(() => {
        environment.apiBaseUrl = original;
        http.verify();
    });

    it('prefixes /api calls with the configured base URL, without doubling the slash', async () => {
        environment.apiBaseUrl = 'https://gateway.test/';
        const response = firstValueFrom(client.get('/api/products'));
        http.expectOne('https://gateway.test/api/products').flush([]);
        await response;
    });

    it('leaves /api calls relative when no base URL is set', async () => {
        environment.apiBaseUrl = '';
        const response = firstValueFrom(client.get('/api/products'));
        http.expectOne('/api/products').flush([]);
        await response;
    });

    it('does not touch other URLs', async () => {
        environment.apiBaseUrl = 'https://gateway.test';
        const response = firstValueFrom(client.get('https://cdn.test/api/x.json'));
        http.expectOne('https://cdn.test/api/x.json').flush({});
        await response;
        expect(apiUrl('/api/a')).toBe('https://gateway.test/api/a');
    });
});

describe('resolveApiRequest', () => {
    const original = environment.apiBaseUrl;
    afterEach(() => (environment.apiBaseUrl = original));

    it('accepts absolute requests only inside the configured API', () => {
        environment.apiBaseUrl = 'https://localhost:7189/';
        expect(resolveApiRequest('/api/users?skip=1')).toBe('https://localhost:7189/api/users?skip=1');
        expect(resolveApiRequest('https://localhost:7189/api/users')).toBe('https://localhost:7189/api/users');
        expect(resolveApiRequest('https://localhost:7189.evil.test/api/users')).toBeNull();
        expect(resolveApiRequest('https://localhost.evil.test:7189/api/users')).toBeNull();
        expect(resolveApiRequest('https://localhost:7190/api/users')).toBeNull();
        expect(resolveApiRequest('https://localhost:7189/other')).toBeNull();
    });

    it('supports same-origin deployments with an empty base', () => {
        environment.apiBaseUrl = '';
        expect(resolveApiRequest('/api/users')).toBe('/api/users');
        expect(resolveApiRequest('https://cdn.test/api/users')).toBeNull();
    });
});
