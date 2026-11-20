import { HttpInterceptorFn } from '@angular/common/http';
import { environment } from '../../environments/environment';

export function apiUrl(path: string): string {
    return environment.apiBaseUrl.replace(/\/+$/, '') + path;
}

// Components call relative /api paths; this points them at environment.apiBaseUrl.
export const apiBaseUrlInterceptor: HttpInterceptorFn = (request, next) =>
    next(request.url.startsWith('/api/') ? request.clone({ url: apiUrl(request.url) }) : request);

// The URL to send credentials to, or null when the request leaves our API (another origin or path), so the access token
// never reaches a third party.
export function resolveApiRequest(url: string): string | null {
    const candidate = url.startsWith('/api/') ? apiUrl(url) : url;
    const base = new URL(apiUrl('/api/'), window.location.origin);
    let target: URL;
    try {
        target = new URL(candidate, window.location.origin);
    } catch {
        return null;
    }
    return target.origin === base.origin && target.pathname.startsWith(base.pathname) ? candidate : null;
}
