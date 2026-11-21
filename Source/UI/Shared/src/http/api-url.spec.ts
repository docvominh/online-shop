import { TestBed } from '@angular/core/testing';
import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL, apiBaseUrlInterceptor, apiUrl, resolveApiRequest } from './api-url';

describe('apiBaseUrlInterceptor', () => {
    let http: HttpTestingController;
    let client: HttpClient;

    function setUp(baseUrl?: string) {
        TestBed.configureTestingModule({
            providers: [
                provideHttpClient(withInterceptors([apiBaseUrlInterceptor])),
                provideHttpClientTesting(),
                ...(baseUrl === undefined ? [] : [{ provide: API_BASE_URL, useValue: baseUrl }]),
            ],
        });
        http = TestBed.inject(HttpTestingController);
        client = TestBed.inject(HttpClient);
    }
    afterEach(() => http.verify());

    it('prefixes /api calls with the configured base URL, without doubling the slash', async () => {
        setUp('https://gateway.test/');
        const response = firstValueFrom(client.get('/api/products'));
        http.expectOne('https://gateway.test/api/products').flush([]);
        await response;
    });

    it('leaves /api calls relative when no base URL is provided', async () => {
        setUp();
        const response = firstValueFrom(client.get('/api/products'));
        http.expectOne('/api/products').flush([]);
        await response;
    });

    it('does not touch other URLs', async () => {
        setUp('https://gateway.test');
        const response = firstValueFrom(client.get('https://cdn.test/api/x.json'));
        http.expectOne('https://cdn.test/api/x.json').flush({});
        await response;
        expect(apiUrl('https://gateway.test', '/api/a')).toBe('https://gateway.test/api/a');
    });
});

describe('resolveApiRequest', () => {
    it('accepts absolute requests only inside the configured API', () => {
        const base = 'https://localhost:7189/';
        expect(resolveApiRequest(base, '/api/users?skip=1')).toBe('https://localhost:7189/api/users?skip=1');
        expect(resolveApiRequest(base, 'https://localhost:7189/api/users')).toBe('https://localhost:7189/api/users');
        expect(resolveApiRequest(base, 'https://localhost:7189.evil.test/api/users')).toBeNull();
        expect(resolveApiRequest(base, 'https://localhost.evil.test:7189/api/users')).toBeNull();
        expect(resolveApiRequest(base, 'https://localhost:7190/api/users')).toBeNull();
        expect(resolveApiRequest(base, 'https://localhost:7189/other')).toBeNull();
    });

    it('supports same-origin deployments with an empty base', () => {
        expect(resolveApiRequest('', '/api/users')).toBe('/api/users');
        expect(resolveApiRequest('', 'https://cdn.test/api/users')).toBeNull();
    });
});
