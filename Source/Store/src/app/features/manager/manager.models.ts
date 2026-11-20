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
}
