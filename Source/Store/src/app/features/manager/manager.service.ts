import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { ManagedProduct, ManagedTag, ProductForm, SaveProductRequest, SaveTagRequest } from './manager.models';

// Admin-only endpoints under /api/manager (Product.Api).
@Injectable({ providedIn: 'root' })
export class ManagerService {
    private readonly http = inject(HttpClient);

    products(): Promise<ManagedProduct[]> {
        return firstValueFrom(this.http.get<ManagedProduct[]>('/api/manager/products'));
    }

    product(id: string): Promise<ProductForm> {
        return firstValueFrom(this.http.get<ProductForm>(`/api/manager/products/${id}`));
    }

    saveProduct(id: string | null, request: SaveProductRequest): Promise<ProductForm> {
        return firstValueFrom(
            id === null ? this.http.post<ProductForm>('/api/manager/products', request) : this.http.put<ProductForm>(`/api/manager/products/${id}`, request),
        );
    }

    tags(): Promise<ManagedTag[]> {
        return firstValueFrom(this.http.get<ManagedTag[]>('/api/manager/tags'));
    }

    async saveTag(id: string | null, request: SaveTagRequest): Promise<void> {
        await firstValueFrom(id === null ? this.http.post('/api/manager/tags', request) : this.http.put(`/api/manager/tags/${id}`, request));
    }
}
