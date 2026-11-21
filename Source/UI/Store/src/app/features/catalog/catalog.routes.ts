import { Routes } from '@angular/router';
import { HomeComponent } from './home/home.component';
import { ProductDetailComponent } from './product-detail/product-detail.component';
import { CategoryComponent } from './category/category.component';
import { SearchComponent } from './search/search.component';

// Loaded with the app: the home page is where most visitors land.
export default [
    { path: '', pathMatch: 'full', component: HomeComponent },
    { path: 'category/:slug', component: CategoryComponent },
    { path: 'product/:url', component: ProductDetailComponent },
    { path: 'search', component: SearchComponent },
] satisfies Routes;
