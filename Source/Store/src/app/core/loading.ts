import { Injectable, inject, signal } from '@angular/core';
import { HttpInterceptorFn } from '@angular/common/http';
import { finalize } from 'rxjs';

// Requests that finish faster than this never show the spinner, so it does not flicker.
export const LOADING_DELAY_MS = 200;

// Counts in-flight HTTP requests so overlapping requests keep the spinner up until the last one ends.
@Injectable({ providedIn: 'root' })
export class LoadingService {
    private pending = 0;
    private timer?: ReturnType<typeof setTimeout>;
    private readonly visible = signal(false);
    readonly loading = this.visible.asReadonly();

    start(): void {
        if (this.pending++ === 0) this.timer = setTimeout(() => this.visible.set(true), LOADING_DELAY_MS);
    }

    stop(): void {
        if (this.pending === 0 || --this.pending > 0) return;
        clearTimeout(this.timer);
        this.visible.set(false);
    }
}

export const loadingInterceptor: HttpInterceptorFn = (request, next) => {
    const loading = inject(LoadingService);
    loading.start();
    // finalize also runs on errors and on cancelled (unsubscribed) requests.
    return next(request).pipe(finalize(() => loading.stop()));
};
