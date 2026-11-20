import { apiUrl } from '../api-url';
import { TestBed, fakeAsync, tick } from '@angular/core/testing';
import { TimeoutError } from 'rxjs';
import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { AuthService } from './auth.service';
import { authInterceptor } from './auth.interceptor';

describe('Angular authentication', () => {
    let auth: AuthService;
    let http: HttpTestingController;
    const response = () => ({
        accessToken: 'header.' + btoa(JSON.stringify({ exp: Math.floor(Date.now() / 1000) + 3600 })) + '.signature',
        expiresAt: new Date(Date.now() + 3600000).toISOString(),
    });

    beforeEach(() => {
        TestBed.configureTestingModule({ providers: [provideHttpClient(withInterceptors([authInterceptor])), provideHttpClientTesting()] });
        auth = TestBed.inject(AuthService);
        http = TestBed.inject(HttpTestingController);
    });
    afterEach(() => http.verify());

    it('restores a session from the cookie and shares concurrent refreshes', async () => {
        const initialized = auth.initialize();
        const refresh = auth.refresh();
        const request = http.expectOne(apiUrl('/api/auth/refresh'));
        expect(request.request.withCredentials).toBeTrue();
        expect(request.request.headers.has('Authorization')).toBeFalse();
        request.flush(response());
        await Promise.all([initialized, refresh]);
        expect(auth.isAuthenticated()).toBeTrue();
        expect(auth.isInitializing()).toBeFalse();
    });

    it('signs in with the cookie and exposes the user from the token', async () => {
        const initialized = auth.initialize();
        http.expectOne(apiUrl('/api/auth/refresh')).flush(null, { status: 401, statusText: 'Unauthorized' });
        await initialized;
        const signedIn = auth.login({ email: 'admin@shop.test', password: 'Admin123!' });
        await Promise.resolve();
        const request = http.expectOne(apiUrl('/api/auth/login'));
        expect(request.request.withCredentials).toBeTrue();
        const claims = { name: 'Shop Admin', email: 'admin@shop.test', roles: 'Admin', exp: Math.floor(Date.now() / 1000) + 900 };
        request.flush({ accessToken: 'header.' + btoa(JSON.stringify(claims)) + '.signature', expiresAt: new Date(Date.now() + 900000).toISOString() });
        await signedIn;
        expect(auth.isAuthenticated()).toBeTrue();
        expect(auth.user()).toEqual({ name: 'Shop Admin', email: 'admin@shop.test', roles: ['Admin'], exp: claims.exp });
    });

    it('finishes initialization when there is no refresh cookie', async () => {
        const initialized = auth.initialize();
        http.expectOne(apiUrl('/api/auth/refresh')).flush(null, { status: 401, statusText: 'Unauthorized' });
        await initialized;
        expect(auth.getAccessToken()).toBeNull();
        expect(auth.isInitializing()).toBeFalse();
    });

    it('clears local state even if revocation fails', async () => {
        const initialized = auth.initialize();
        http.expectOne(apiUrl('/api/auth/refresh')).flush(response());
        await initialized;
        const logout = auth.logout();
        const rejected = expectAsync(logout).toBeRejected();
        await Promise.resolve();
        await Promise.resolve();
        const request = http.expectOne(apiUrl('/api/auth/revoke'));
        expect(request.request.headers.get('Authorization')).toContain('Bearer ');
        expect(request.request.withCredentials).toBeTrue();
        request.flush(null, { status: 500, statusText: 'Server error' });
        await rejected;
        expect(auth.getAccessToken()).toBeNull();
    });

    it('does not attach credentials to a third-party request', () => {
        TestBed.inject(HttpClient).get('https://example.com/data').subscribe();
        const request = http.expectOne('https://example.com/data');
        expect(request.request.headers.has('Authorization')).toBeFalse();
        expect(request.request.withCredentials).toBeFalse();
        request.flush({});
    });

    it('posts account requests without credentials or a session', async () => {
        const cases: [Promise<void>, string, object][] = [
            [auth.register({ email: 'a@b.c', firstName: 'A', password: 'secret1', confirmPassword: 'secret1' }), 'register', { email: 'a@b.c' }],
            [auth.confirmEmail({ userId: 'u', code: 'c' }), 'confirm-email', { userId: 'u', code: 'c' }],
            [auth.forgotPassword({ email: 'a@b.c' }), 'forgot-password', { email: 'a@b.c' }],
            [auth.resetPassword({ email: 'a@b.c', code: 'c', password: 'p', confirmPassword: 'p' }), 'reset-password', { code: 'c' }],
        ];
        for (const [promise, path, body] of cases) {
            const request = http.expectOne(apiUrl('/api/auth/' + path));
            expect(request.request.method).toBe('POST');
            expect(request.request.body).toEqual(jasmine.objectContaining(body));
            expect(request.request.withCredentials).toBeFalse();
            request.flush(null, { status: 204, statusText: 'No Content' });
            await promise;
        }
        expect(auth.isAuthenticated()).toBeFalse();
    });

    it('gives up on an auth request after 15 seconds', fakeAsync(() => {
        let error: unknown;
        auth.forgotPassword({ email: 'a@b.c' }).catch(e => (error = e));
        const request = http.expectOne(apiUrl('/api/auth/forgot-password'));

        tick(14999);
        expect(error).toBeUndefined();
        tick(1);
        expect(error).toBeInstanceOf(TimeoutError);
        expect(request.cancelled).toBeTrue();
    }));

    it('rejects an account request with the validation problem', async () => {
        const register = auth.register({ email: 'a@b.c', firstName: 'A', password: 'secret1', confirmPassword: 'secret1' });
        const rejected = expectAsync(register).toBeRejected();
        http.expectOne(apiUrl('/api/auth/register')).flush({ errors: { DuplicateUserName: ['Taken'] } }, { status: 400, statusText: 'Bad Request' });
        await rejected;
    });
});
