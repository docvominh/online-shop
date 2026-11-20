import { TestBed, fakeAsync, tick } from '@angular/core/testing';
import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { LOADING_DELAY_MS, LoadingService, loadingInterceptor } from './loading';

describe('loadingInterceptor', () => {
    let http: HttpClient;
    let backend: HttpTestingController;
    let loading: LoadingService;

    beforeEach(() => {
        TestBed.configureTestingModule({
            providers: [provideHttpClient(withInterceptors([loadingInterceptor])), provideHttpClientTesting()],
        });
        http = TestBed.inject(HttpClient);
        backend = TestBed.inject(HttpTestingController);
        loading = TestBed.inject(LoadingService);
    });
    afterEach(() => backend.verify());

    it('is not loading when no request is pending', () => {
        expect(loading.loading()).toBeFalse();
    });

    it('shows the spinner only after the delay', fakeAsync(() => {
        http.get('/api/a').subscribe();
        tick(LOADING_DELAY_MS - 1);
        expect(loading.loading()).toBeFalse();
        tick(1);
        expect(loading.loading()).toBeTrue();
        backend.expectOne('/api/a').flush({});
        expect(loading.loading()).toBeFalse();
    }));

    it('never shows the spinner for a fast request', fakeAsync(() => {
        http.get('/api/a').subscribe();
        tick(LOADING_DELAY_MS / 2);
        backend.expectOne('/api/a').flush({});
        tick(LOADING_DELAY_MS);
        expect(loading.loading()).toBeFalse();
    }));

    it('stops loading when a request fails', fakeAsync(() => {
        http.get('/api/a').subscribe({ error: () => {} });
        tick(LOADING_DELAY_MS);
        backend.expectOne('/api/a').flush(null, { status: 500, statusText: 'Server Error' });
        expect(loading.loading()).toBeFalse();
    }));

    it('keeps loading until the last overlapping request ends', fakeAsync(() => {
        http.get('/api/a').subscribe();
        http.get('/api/b').subscribe();
        tick(LOADING_DELAY_MS);
        backend.expectOne('/api/a').flush({});
        expect(loading.loading()).toBeTrue();
        backend.expectOne('/api/b').flush({});
        expect(loading.loading()).toBeFalse();
    }));

    it('stops loading when a request is cancelled', fakeAsync(() => {
        const subscription = http.get('/api/a').subscribe();
        const request = backend.expectOne('/api/a');
        tick(LOADING_DELAY_MS);
        subscription.unsubscribe();
        expect(request.cancelled).toBeTrue();
        expect(loading.loading()).toBeFalse();
    }));

    it('never counts below zero', fakeAsync(() => {
        loading.stop();
        loading.start();
        tick(LOADING_DELAY_MS);
        expect(loading.loading()).toBeTrue();
        loading.stop();
        expect(loading.loading()).toBeFalse();
    }));
});
