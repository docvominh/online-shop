import { Routes } from '@angular/router';
import { LoginComponent, LoginLinks, NO_ACCESS_PATH, adminGuard, authGuard } from '@shop/shared';
import { environment } from '../environments/environment';
import { NoAccessComponent } from './no-access.component';

// Every page except sign-in needs an Admin. Registration and password emails belong to the Store.
export const routes: Routes = [
    {
        path: 'login',
        component: LoginComponent,
        title: 'Sign in',
        data: { loginLinks: { forgotPasswordUrl: `${environment.storeUrl}/forgot-password` } satisfies LoginLinks },
    },
    { path: NO_ACCESS_PATH.slice(1), component: NoAccessComponent, title: 'No access' },
    // Lazy, so the sign-in page loads without the Markdown editor.
    { path: '', canActivate: [authGuard, adminGuard], loadChildren: () => import('./features/manager/manager.routes') },
    { path: '**', redirectTo: '' },
];
