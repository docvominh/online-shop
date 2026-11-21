import { APP_INITIALIZER, EnvironmentProviders, Provider } from '@angular/core';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { TitleStrategy } from '@angular/router';
import { AuthService } from './auth/auth.service';
import { authInterceptor } from './auth/auth.interceptor';
import { API_BASE_URL, apiBaseUrlInterceptor } from './http/api-url';
import { loadingInterceptor } from './http/loading';
import { AppTitleStrategy } from './title-strategy';

// What every shop app needs: HTTP with the loading, base URL and auth interceptors, page titles, and the session
// restored from the refresh cookie before the first page (the access token itself only lives in memory).
export function provideShopCore(options: { apiBaseUrl: string }): (Provider | EnvironmentProviders)[] {
    return [
        { provide: API_BASE_URL, useValue: options.apiBaseUrl },
        { provide: TitleStrategy, useClass: AppTitleStrategy },
        provideHttpClient(withInterceptors([loadingInterceptor, apiBaseUrlInterceptor, authInterceptor])),
        {
            provide: APP_INITIALIZER,
            multi: true,
            deps: [AuthService],
            useFactory: (auth: AuthService) => () => auth.initialize(),
        },
    ];
}
