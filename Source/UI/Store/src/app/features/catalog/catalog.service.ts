import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { Params } from '@angular/router';
import { LaptopPage, ProductDetail, ProductSummary } from './catalog.models';

// Public catalog endpoints of Product.Api.
@Injectable({ providedIn: 'root' })
export class CatalogService {
    private readonly http = inject(HttpClient);

    // Published products, in stock first, then newest. A category is a tag: its slug is the tag name.
    products(filter: { search?: string; tag?: string } = {}): Promise<ProductSummary[]> {
        return firstValueFrom(this.http.get<ProductSummary[]>('/api/products', { params: filter }));
    }

    // The laptop finder. The page's query parameters are the Api's (lines, chipMakers, yearFrom, sort, page...).
    laptops(query: Params): Promise<LaptopPage> {
        return firstValueFrom(this.http.get<LaptopPage>('/api/products/laptops', { params: query }));
    }

    product(url: string): Promise<ProductDetail> {
        return firstValueFrom(this.http.get<ProductDetail>(`/api/products/${encodeURIComponent(url)}`));
    }
}
