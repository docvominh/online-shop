import { InjectionToken, inject } from '@angular/core';
import { HttpInterceptorFn } from '@angular/common/http';

// Prefix for /api calls; empty means the same origin (the dev proxy locally, the API gateway once deployed).
// Each app provides it from its environment through provideShopCore.
export const API_BASE_URL = new InjectionToken<string>('API_BASE_URL', { providedIn: 'root', factory: () => '' });

export function apiUrl(baseUrl: string, path: string): string {
    return baseUrl.replace(/\/+$/, '') + path;
}

// Components call relative /api paths; this points them at API_BASE_URL.
export const apiBaseUrlInterceptor: HttpInterceptorFn = (request, next) => {
    const baseUrl = inject(API_BASE_URL);
    return next(request.url.startsWith('/api/') ? request.clone({ url: apiUrl(baseUrl, request.url) }) : request);
};

// The URL to send credentials to, or null when the request leaves our API (another origin or path), so the access token
// never reaches a third party.
export function resolveApiRequest(baseUrl: string, url: string): string | null {
    const candidate = url.startsWith('/api/') ? apiUrl(baseUrl, url) : url;
    const base = new URL(apiUrl(baseUrl, '/api/'), window.location.origin);
    let target: URL;
    try {
        target = new URL(candidate, window.location.origin);
    } catch {
        return null;
    }
    return target.origin === base.origin && target.pathname.startsWith(base.pathname) ? candidate : null;
}
