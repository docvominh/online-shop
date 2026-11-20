import { Routes } from '@angular/router';
import { ManagerLayoutComponent } from './manager-layout.component';
import { ProductListComponent } from './products/product-list/product-list.component';
import { ProductComposeComponent } from './products/product-compose/product-compose.component';
import { TagListComponent } from './tags/tag-list/tag-list.component';

// Lazy loaded from app.routes.ts, so the editor stays out of the main bundle.
// Orders, revenue and posts come back with their features.
export default [
    {
        path: '',
        component: ManagerLayoutComponent,
        children: [
            { path: '', pathMatch: 'full', redirectTo: 'products' },
            { path: 'products', component: ProductListComponent },
            { path: 'products/new', component: ProductComposeComponent },
            { path: 'products/:id', component: ProductComposeComponent },
            { path: 'tags', component: TagListComponent },
        ],
    },
] satisfies Routes;
