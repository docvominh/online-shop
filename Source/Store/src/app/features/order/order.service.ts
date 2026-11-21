import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { CartItem } from '../../core/cart.service';
import { CartQuote, CountryOption, OrderDetail, ShippingAddress } from './order.models';

const toRequestItems = (items: readonly CartItem[]) => items.map(item => ({ productId: item.id, quantity: item.quantity }));

// Checkout endpoints of Order.Api.
@Injectable({ providedIn: 'root' })
export class OrderService {
    private readonly http = inject(HttpClient);

    // Prices the cart; products that are gone or unpublished are left out.
    quote(items: readonly CartItem[]): Promise<CartQuote> {
        return firstValueFrom(this.http.post<CartQuote>('/api/orders/quote', { items: toRequestItems(items) }));
    }

    // Places the order and returns its id; stock and payment follow on the order page.
    async checkout(items: readonly CartItem[], customer: ShippingAddress): Promise<string> {
        const response = await firstValueFrom(this.http.post<{ orderId: string }>('/api/orders', { items: toRequestItems(items), customer }));
        return response.orderId;
    }

    order(orderId: string): Promise<OrderDetail> {
        return firstValueFrom(this.http.get<OrderDetail>(`/api/orders/${encodeURIComponent(orderId)}`));
    }

    countries(): Promise<CountryOption[]> {
        return firstValueFrom(this.http.get<CountryOption[]>('/api/countries'));
    }
}
