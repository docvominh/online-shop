import { Routes } from '@angular/router';
import { ManagerLayoutComponent } from './manager-layout.component';
import { ProductListComponent } from './products/product-list/product-list.component';
import { ProductComposeComponent } from './products/product-compose/product-compose.component';
import { TagListComponent } from './tags/tag-list/tag-list.component';
import { InventoryListComponent } from './inventory/inventory-list.component';
import { OrderListComponent } from './orders/order-list/order-list.component';
import { OrderEditComponent } from './orders/order-edit/order-edit.component';
import { RevenueComponent } from './revenue/revenue.component';
import { HealthComponent } from './health/health.component';

// Lazy loaded from app.routes.ts, so the editor and Chart.js stay out of the sign-in page's bundle.
// Posts come back with their feature.
export default [
    {
        path: '',
        component: ManagerLayoutComponent,
        children: [
            { path: '', pathMatch: 'full', redirectTo: 'orders' },
            { path: 'orders', component: OrderListComponent },
            { path: 'orders/:orderNumber', component: OrderEditComponent },
            { path: 'revenue', component: RevenueComponent },
            { path: 'products', component: ProductListComponent },
            { path: 'products/new', component: ProductComposeComponent },
            { path: 'products/:id', component: ProductComposeComponent },
            { path: 'tags', component: TagListComponent },
            { path: 'inventory', component: InventoryListComponent },
            { path: 'health', component: HealthComponent },
        ],
    },
] satisfies Routes;
