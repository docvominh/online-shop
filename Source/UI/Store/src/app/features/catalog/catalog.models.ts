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
    // Null when the product is not a laptop.
    spec?: LaptopSpec | null;
    // The photo's credit and licence (HTML from Markdown); free licences require it to be shown.
    imageCreditHtml?: string | null;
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

export interface LaptopSpec {
    manufacturer: string;
    productLine: ProductLine;
    modelName: string;
    releaseDate: string;
    discontinuedDate?: string | null;
    processor: string;
    processorMaker: string;
    architecture: string;
    cpuCores: number;
    clockGhz: number;
    screenInches: number;
    resolutionWidth: number;
    resolutionHeight: number;
    weightKg: number;
    ramMb: number;
    storageMb: number;
    storageType: 'Hdd' | 'Ssd';
    batteryHours?: number | null;
    colors: string[];
    features: LaptopFeature[];
}

// A card in the laptop finder: a product summary plus its headline specs.
export interface LaptopSummary extends ProductSummary {
    // The laptop's brand (Apple, Dell); processorMaker is its chip's.
    maker: string;
    productLine: ProductLine;
    year: number;
    processor: string;
    processorMaker: string;
    screenInches: number;
    weightKg: number;
    ramMb: number;
    storageMb: number;
}

export interface FacetCount {
    value: string;
    count: number;
}

export interface ValueRange {
    min: number;
    max: number;
}

// Each list counts what its values would give with every other filter applied.
export interface LaptopFacets {
    makers: FacetCount[];
    lines: FacetCount[];
    chipMakers: FacetCount[];
    architectures: FacetCount[];
    years: FacetCount[];
    colors: FacetCount[];
    price?: ValueRange | null;
    weightKg?: ValueRange | null;
    screenInches?: ValueRange | null;
}

export interface LaptopPage {
    items: LaptopSummary[];
    total: number;
    page: number;
    pageSize: number;
    facets: LaptopFacets;
}

// A titled product grid: a category page, search results, or a section of the home page.
export interface HomeCategory {
    name: string;
    slug: string;
    productCount: number;
    products: ProductSummary[];
}
