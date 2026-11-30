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
    // Null for a product that is not a laptop.
    spec?: LaptopSpecForm | null;
    // Markdown: who took the photo and its licence, e.g. Photo: [Author](https://commons.wikimedia.org/wiki/File:…) · CC BY-SA 4.0
    imageCredit?: string | null;
}

export type ProductLine =
    | 'MacintoshPortable'
    | 'PowerBook'
    | 'PowerBookDuo'
    | 'IBook'
    | 'MacBook'
    | 'MacBookAir'
    | 'MacBookPro'
    | 'MacBookNeo'
    | 'Xps'
    | 'Latitude'
    | 'Inspiron'
    | 'Precision'
    | 'Alienware'
    | 'Vostro'
    | 'ThinkPad'
    | 'Yoga'
    | 'Legion'
    | 'IdeaPad'
    | 'ThinkBook'
    | 'Spectre'
    | 'Envy'
    | 'Pavilion'
    | 'Omen'
    | 'EliteBook'
    | 'ZBook'
    | 'OmniBook'
    | 'Zenbook'
    | 'Vivobook'
    | 'Rog'
    | 'Tuf'
    | 'ProArt'
    | 'ExpertBook'
    | 'Swift'
    | 'Aspire'
    | 'Predator'
    | 'Nitro'
    | 'TravelMate'
    | 'Titan'
    | 'Raider'
    | 'Stealth'
    | 'Katana'
    | 'Prestige'
    | 'Modern'
    | 'GalaxyBook'
    | 'GalaxyBookPro'
    | 'GalaxyBookUltra'
    | 'GalaxyBookEdge'
    | 'SurfaceLaptop'
    | 'SurfaceLaptopGo'
    | 'SurfaceLaptopStudio'
    | 'Blade'
    | 'Aorus'
    | 'Aero'
    | 'GigabyteGaming';

export type LaptopFeature =
    'Backlit' | 'Retina' | 'MagSafe' | 'Thunderbolt' | 'UsbC' | 'TouchId' | 'TouchBar' | 'ProMotion' | 'Touchscreen' | 'Oled' | 'Fingerprint' | 'HighRefresh';

// A laptop's specification (Product.Api SaveLaptopSpecRequest). Dates are yyyy-mm-dd; sizes are in MB.
export interface LaptopSpecForm {
    manufacturerId: string;
    processorId: string;
    productLine: ProductLine;
    modelName: string;
    releaseDate: string;
    discontinuedDate?: string | null;
    screenInches: number | null;
    resolutionWidth: number | null;
    resolutionHeight: number | null;
    weightKg: number | null;
    ramMb: number | null;
    storageMb: number | null;
    storageType: 'Hdd' | 'Ssd';
    batteryHours?: number | null;
    colors: string[];
    features: LaptopFeature[];
}

export interface ManufacturerOption {
    id: string;
    name: string;
}

export interface ProcessorOption {
    id: string;
    name: string;
    manufacturer: string;
    architecture: string;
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
