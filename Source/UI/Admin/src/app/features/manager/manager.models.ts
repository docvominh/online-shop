import { ShippingAddress } from '@shop/shared';

export interface ManagedTag {
    id: string;
    name: string;
    description?: string | null;
    path?: string | null;
}

export interface SaveTagRequest {
    name: string;
    description?: string | null;
    path?: string | null;
}

export type ProductSize = 'Small' | 'Medium' | 'Large';

export interface ManagedProduct {
    id: string;
    friendlyUrl: string;
    name: string;
    productImage: string;
    shortDescription?: string | null;
    price: number;
    priceDiscounted?: number | null;
    pricePartner?: number | null;
    publish: boolean;
    publishedDate?: string | null;
    tags: ManagedTag[];
}

export interface ProductForm {
    id?: string;
    friendlyUrl: string;
    name: string;
    productImage: string;
    shortDescription?: string | null;
    description?: string | null;
    productSize: ProductSize;
    price: number | null;
    priceDiscounted?: number | null;
    pricePartner?: number | null;
    publish: boolean;
    tagIds: string[];
}

export interface SaveProductRequest extends Omit<ProductForm, 'id' | 'tagIds'> {
    selectedTagIds: string[];
    // Files uploaded while creating the product; saving links them to it.
    fileIds?: string[];
}

// A product image or document in Blob storage (Product.Api /api/manager/files).
export interface ManagedFile {
    id: string;
    name: string;
    url: string;
    size: number;
}

// Inventory.Api's stock record. Available = onHand - reserved; reserved units belong to unpaid orders.
export interface StockLevel {
    productId: string;
    onHand: number;
    reserved: number;
    available: number;
}

// Order.Api: the checkout saga's states, then Shipped and Done, recorded by the admin on a paid order.
export type OrderStatus = 'Submitted' | 'AwaitingPayment' | 'Paid' | 'Shipped' | 'Done' | 'Rejected' | 'Cancelled';

export interface ManagedOrderSummary {
    orderNumber: number;
    orderId: string;
    createdOn: string;
    status: OrderStatus;
    customerName: string;
    email: string;
    shippingAddress: string;
    items: { name: string; quantity: number }[];
    total: number;
}

export interface ManagedOrderLine {
    productId: string;
    name: string;
    unitPrice: number;
    quantity: number;
    subtotal: number;
}

export interface ManagedOrder {
    orderNumber: number;
    // Opens the customer's order page in the Store.
    orderId: string;
    createdOn: string;
    status: OrderStatus;
    failureReason: string | null;
    trackingNumber: string | null;
    shippedOn: string | null;
    completedOn: string | null;
    customer: ShippingAddress;
    items: ManagedOrderLine[];
    subtotal: number;
    gstTax: number;
    shippingFee: number;
    total: number;
}

// A service's /health/ready (Shared.Observability/HealthCheckExtensions.cs).
export type HealthStatus = 'Healthy' | 'Degraded' | 'Unhealthy';

export interface HealthReport {
    status: HealthStatus;
    durationMs: number;
    checks: { name: string; status: HealthStatus; durationMs: number }[];
}
