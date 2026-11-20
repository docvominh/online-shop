import { APP_INITIALIZER, ApplicationConfig, provideZoneChangeDetection } from '@angular/core';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { TitleStrategy, provideRouter } from '@angular/router';
import { loadingInterceptor } from './core/loading';
import { apiBaseUrlInterceptor } from './core/api-url';
import { AuthService } from './core/auth/auth.service';
import { authInterceptor } from './core/auth/auth.interceptor';
import { AppTitleStrategy } from './core/title-strategy';

import { routes } from './app.routes';

export const appConfig: ApplicationConfig = {
    providers: [
        provideZoneChangeDetection({ eventCoalescing: true }),
        provideRouter(routes),
        { provide: TitleStrategy, useClass: AppTitleStrategy },
        provideHttpClient(withInterceptors([loadingInterceptor, apiBaseUrlInterceptor, authInterceptor])),
        // Restores the session from the refresh cookie; the access token itself only lives in memory.
        {
            provide: APP_INITIALIZER,
            multi: true,
            deps: [AuthService],
            useFactory: (auth: AuthService) => () => auth.initialize(),
        },
    ],
};
