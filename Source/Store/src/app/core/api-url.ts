import { HttpInterceptorFn } from '@angular/common/http';
import { environment } from '../../environments/environment';

export function apiUrl(path: string): string {
    return environment.apiBaseUrl.replace(/\/+$/, '') + path;
}

// Components call relative /api paths; this points them at environment.apiBaseUrl.
export const apiBaseUrlInterceptor: HttpInterceptorFn = (request, next) =>
    next(request.url.startsWith('/api/') ? request.clone({ url: apiUrl(request.url) }) : request);
