import { ApplicationConfig, provideZoneChangeDetection } from '@angular/core';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { loadingInterceptor } from './core/loading';
import { apiBaseUrlInterceptor } from './core/api-url';
import { TitleStrategy, provideRouter } from '@angular/router';
import { AppTitleStrategy } from './core/title-strategy';

import { routes } from './app.routes';

export const appConfig: ApplicationConfig = {
    providers: [
        provideZoneChangeDetection({ eventCoalescing: true }),
        provideRouter(routes),
        { provide: TitleStrategy, useClass: AppTitleStrategy },
        provideHttpClient(withInterceptors([loadingInterceptor, apiBaseUrlInterceptor])),
    ],
};
