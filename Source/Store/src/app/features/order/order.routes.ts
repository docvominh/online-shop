import { Routes } from '@angular/router';
import { CartComponent } from './cart/cart.component';
import { OrderDetailComponent } from './order-detail/order-detail.component';

// Under /order. Guests can check out; the order id in the link is what lets them see the order again.
export default [
    { path: 'cart', component: CartComponent, title: 'Cart' },
    { path: ':orderId', component: OrderDetailComponent, title: 'Order' },
] satisfies Routes;
