// Public view of a product from Product.Api; partner pricing is never sent.
export interface ProductSummary {
    id: string;
    friendlyUrl: string;
    name: string;
    productImage: string;
    shortDescription?: string | null;
    price: number;
    priceDiscounted?: number | null;
    // Units a customer can buy now (Inventory's on hand minus reserved); 0 is out of stock.
    available: number;
}

export interface ProductDetail extends ProductSummary {
    descriptionHtml: string;
    // Large items add to the shipping fee.
    largeItem: boolean;
    tags: string[];
    // Only in a signed-in admin's preview of an unpublished product; customers never get drafts.
    draft: boolean;
}

// A titled product grid: a category page, search results, or a section of the home page.
export interface HomeCategory {
    name: string;
    slug: string;
    productCount: number;
    products: ProductSummary[];
}
