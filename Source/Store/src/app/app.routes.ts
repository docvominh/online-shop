import { Routes } from '@angular/router';
import catalogRoutes from './features/catalog/catalog.routes';

// One entry per feature folder. Ported feature by feature from custom-electrical; login, cart, orders and posts come later.
export const routes: Routes = [
    ...catalogRoutes,
    // No login yet: Product.Api still requires an Admin token for /api/manager (see proxy.conf.mjs).
    { path: 'manager', loadChildren: () => import('./features/manager/manager.routes') },
    { path: '**', redirectTo: '' },
];
