import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { ShippingAddress } from '@shop/shared';
import {
    HealthReport,
    ManagedFile,
    ManagedOrder,
    ManagedOrderSummary,
    ManagedProduct,
    ManagedTag,
    ManufacturerOption,
    ProcessorOption,
    ProductForm,
    SaveProductRequest,
    SaveTagRequest,
    StockLevel,
} from './manager.models';

// Admin-only endpoints under /api/manager: orders and revenue (Order.Api), products and tags (Product.Api), stock
// (Inventory.Api). Plus each service's health (/api/health/<service>).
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

    // Choices for a laptop's specification.
    manufacturers(): Promise<ManufacturerOption[]> {
        return firstValueFrom(this.http.get<ManufacturerOption[]>('/api/manager/manufacturers'));
    }

    processors(): Promise<ProcessorOption[]> {
        return firstValueFrom(this.http.get<ProcessorOption[]>('/api/manager/processors'));
    }

    files(productId: string): Promise<ManagedFile[]> {
        return firstValueFrom(this.http.get<ManagedFile[]>('/api/manager/files', { params: { productId } }));
    }

    // Without a product id while creating one; saving the product links the uploads (SaveProductRequest.fileIds).
    uploadFiles(productId: string | null, files: File[]): Promise<ManagedFile[]> {
        const form = new FormData();
        if (productId) form.append('productId', productId);
        files.forEach(file => form.append('files', file));
        return firstValueFrom(this.http.post<ManagedFile[]>('/api/manager/files', form));
    }

    async deleteFile(id: string): Promise<void> {
        await firstValueFrom(this.http.delete(`/api/manager/files/${id}`));
    }

    tags(): Promise<ManagedTag[]> {
        return firstValueFrom(this.http.get<ManagedTag[]>('/api/manager/tags'));
    }

    async saveTag(id: string | null, request: SaveTagRequest): Promise<void> {
        await firstValueFrom(id === null ? this.http.post('/api/manager/tags', request) : this.http.put(`/api/manager/tags/${id}`, request));
    }

    stock(): Promise<StockLevel[]> {
        return firstValueFrom(this.http.get<StockLevel[]>('/api/manager/stock'));
    }

    // Sets the counted units on hand; the first save creates the product's stock record.
    setStock(productId: string, onHand: number): Promise<StockLevel> {
        return firstValueFrom(this.http.put<StockLevel>(`/api/manager/stock/${productId}`, { onHand }));
    }

    // Newest first, at most 100; the search matches order number, customer name, email, phone or address.
    orders(search = ''): Promise<ManagedOrderSummary[]> {
        return firstValueFrom(this.http.get<ManagedOrderSummary[]>('/api/manager/orders', { params: { search } }));
    }

    order(orderNumber: number): Promise<ManagedOrder> {
        return firstValueFrom(this.http.get<ManagedOrder>(`/api/manager/orders/${orderNumber}`));
    }

    changeAddress(orderNumber: number, address: ShippingAddress): Promise<ManagedOrder> {
        return firstValueFrom(this.http.put<ManagedOrder>(`/api/manager/orders/${orderNumber}/address`, address));
    }

    // The customer is emailed the first time; calling it again corrects the tracking number.
    shipOrder(orderNumber: number, trackingNumber: string): Promise<ManagedOrder> {
        return firstValueFrom(this.http.post<ManagedOrder>(`/api/manager/orders/${orderNumber}/ship`, { trackingNumber }));
    }

    // The bank transfer arrived. The order turns Paid a moment later, once the saga has run.
    markPaid(orderNumber: number): Promise<ManagedOrder> {
        return firstValueFrom(this.http.post<ManagedOrder>(`/api/manager/orders/${orderNumber}/mark-paid`, null));
    }

    completeOrder(orderNumber: number): Promise<ManagedOrder> {
        return firstValueFrom(this.http.post<ManagedOrder>(`/api/manager/orders/${orderNumber}/complete`, null));
    }

    async deleteOrder(orderNumber: number): Promise<void> {
        await firstValueFrom(this.http.delete(`/api/manager/orders/${orderNumber}`));
    }

    // Paid orders' totals per month, January first.
    revenue(year: number): Promise<number[]> {
        return firstValueFrom(this.http.get<number[]>('/api/manager/revenue', { params: { year } }));
    }

    // A service's /health/ready, through /api/health/<service> (the dev proxy; the API gateway once deployed). Unhealthy
    // comes back as 503 with the same report; null when the service doesn't answer at all.
    async health(service: string): Promise<HealthReport | null> {
        try {
            return await firstValueFrom(this.http.get<HealthReport>(`/api/health/${service}`));
        } catch (error) {
            return error instanceof HttpErrorResponse && error.status === 503 && error.error?.status ? (error.error as HealthReport) : null;
        }
    }
}
