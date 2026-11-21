import { Routes } from '@angular/router';
import catalogRoutes from './features/catalog/catalog.routes';
import accountRoutes from './features/account/account.routes';
import { authGuard } from './core/auth/auth.guard';
import { adminGuard } from './core/auth/user-role.guard';

// One entry per feature folder. Ported feature by feature from custom-electrical; posts and the manager's orders come later.
export const routes: Routes = [
    ...catalogRoutes,
    ...accountRoutes,
    { path: 'order', loadChildren: () => import('./features/order/order.routes') },
    { path: 'manager', canActivate: [authGuard, adminGuard], loadChildren: () => import('./features/manager/manager.routes') },
    { path: '**', redirectTo: '' },
];
