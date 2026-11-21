import { Routes } from '@angular/router';
import catalogRoutes from './features/catalog/catalog.routes';
import accountRoutes from './features/account/account.routes';

// The customer store. One entry per feature folder; admin pages live in the Admin app.
export const routes: Routes = [
    ...catalogRoutes,
    ...accountRoutes,
    { path: 'order', loadChildren: () => import('./features/order/order.routes') },
    { path: '**', redirectTo: '' },
];
