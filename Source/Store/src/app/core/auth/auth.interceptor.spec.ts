import { TestBed } from '@angular/core/testing';
import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { firstValueFrom } from 'rxjs';
import { AuthService } from './auth.service';
import { authInterceptor } from './auth.interceptor';

describe('authInterceptor', () => {
    let http: HttpTestingController;
    let client: HttpClient;
    let token: string | null;
    let auth: { getValidAccessToken: () => Promise<string | null>; getAccessToken: () => string | null; refresh: jasmine.Spy };

    beforeEach(() => {
        token = 'first';
        // A new spy per test: Jasmine runs tests in random order.
        auth = {
            getValidAccessToken: () => Promise.resolve(token),
            getAccessToken: () => token,
            refresh: jasmine.createSpy('refresh').and.callFake(() => {
                token = 'second';
                return Promise.resolve();
            }),
        };
        TestBed.configureTestingModule({
            providers: [provideHttpClient(withInterceptors([authInterceptor])), provideHttpClientTesting(), { provide: AuthService, useValue: auth }],
        });
        http = TestBed.inject(HttpTestingController);
        client = TestBed.inject(HttpClient);
    });
    afterEach(() => http.verify());

    // The interceptor waits for the token before sending.
    const nextRequest = async (url: string) => {
        await new Promise(resolve => setTimeout(resolve));
        return http.expectOne(url);
    };

    it('sends the access token and the cookie to our Api', async () => {
        const response = firstValueFrom(client.get('/api/manager/products'));
        const request = await nextRequest('/api/manager/products');
        expect(request.request.headers.get('Authorization')).toBe('Bearer first');
        expect(request.request.withCredentials).toBeTrue();
        request.flush([]);
        await response;
    });

    it('refreshes once and retries when the token was rejected', async () => {
        const response = firstValueFrom(client.get('/api/manager/products'));
        (await nextRequest('/api/manager/products')).flush(null, { status: 401, statusText: 'Unauthorized' });
        const retry = await nextRequest('/api/manager/products');
        expect(retry.request.headers.get('Authorization')).toBe('Bearer second');
        retry.flush(['ok']);
        expect(await response).toEqual(['ok']);
        expect(auth.refresh).toHaveBeenCalledTimes(1);
    });

    it('passes a 401 through for a guest, without refreshing', async () => {
        token = null;
        const response = firstValueFrom(client.get('/api/manager/products'));
        const request = await nextRequest('/api/manager/products');
        expect(request.request.headers.has('Authorization')).toBeFalse();
        request.flush(null, { status: 401, statusText: 'Unauthorized' });
        await expectAsync(response).toBeRejected();
        expect(auth.refresh).not.toHaveBeenCalled();
    });

    it('never sends the token to another site', async () => {
        const response = firstValueFrom(client.get('https://cdn.test/api/x.json'));
        const request = http.expectOne('https://cdn.test/api/x.json');
        expect(request.request.headers.has('Authorization')).toBeFalse();
        request.flush({});
        await response;
    });
});
