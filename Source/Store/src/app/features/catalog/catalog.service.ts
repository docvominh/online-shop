import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { ProductDetail, ProductSummary } from './catalog.models';

// Public catalog endpoints of Product.Api.
@Injectable({ providedIn: 'root' })
export class CatalogService {
    private readonly http = inject(HttpClient);

    // Published products, newest first. A category is a tag: its slug is the tag name.
    products(filter: { search?: string; tag?: string } = {}): Promise<ProductSummary[]> {
        return firstValueFrom(this.http.get<ProductSummary[]>('/api/products', { params: filter }));
    }

    product(url: string): Promise<ProductDetail> {
        return firstValueFrom(this.http.get<ProductDetail>(`/api/products/${encodeURIComponent(url)}`));
    }
}
