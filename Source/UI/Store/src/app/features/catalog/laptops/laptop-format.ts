import { LaptopFeature, ProductLine } from '../catalog.models';

export const LINE_NAMES: Record<ProductLine, string> = {
    MacintoshPortable: 'Macintosh Portable',
    PowerBook: 'PowerBook',
    PowerBookDuo: 'PowerBook Duo',
    IBook: 'iBook',
    MacBook: 'MacBook',
    MacBookAir: 'MacBook Air',
    MacBookPro: 'MacBook Pro',
    MacBookNeo: 'MacBook Neo',
    Xps: 'XPS',
    Latitude: 'Latitude',
    Inspiron: 'Inspiron',
    Precision: 'Precision',
    Alienware: 'Alienware',
    Vostro: 'Vostro',
    ThinkPad: 'ThinkPad',
    Yoga: 'Yoga',
    Legion: 'Legion',
    IdeaPad: 'IdeaPad',
    ThinkBook: 'ThinkBook',
    Spectre: 'Spectre',
    Envy: 'Envy',
    Pavilion: 'Pavilion',
    Omen: 'Omen',
    EliteBook: 'EliteBook',
    ZBook: 'ZBook',
    OmniBook: 'OmniBook',
    Zenbook: 'Zenbook',
    Vivobook: 'Vivobook',
    Rog: 'ROG',
    Tuf: 'TUF Gaming',
    ProArt: 'ProArt',
    ExpertBook: 'ExpertBook',
    Swift: 'Swift',
    Aspire: 'Aspire',
    Predator: 'Predator',
    Nitro: 'Nitro',
    TravelMate: 'TravelMate',
    Titan: 'Titan',
    Raider: 'Raider',
    Stealth: 'Stealth',
    Katana: 'Katana',
    Prestige: 'Prestige',
    Modern: 'Modern',
    GalaxyBook: 'Galaxy Book',
    GalaxyBookPro: 'Galaxy Book Pro',
    GalaxyBookUltra: 'Galaxy Book Ultra',
    GalaxyBookEdge: 'Galaxy Book Edge',
    SurfaceLaptop: 'Surface Laptop',
    SurfaceLaptopGo: 'Surface Laptop Go',
    SurfaceLaptopStudio: 'Surface Laptop Studio',
    Blade: 'Blade',
    Aorus: 'Aorus',
    Aero: 'Aero',
    GigabyteGaming: 'Gigabyte Gaming',
};

export const FEATURE_NAMES: Record<LaptopFeature, string> = {
    Backlit: 'Backlit keyboard',
    Retina: 'Retina display',
    MagSafe: 'MagSafe',
    Thunderbolt: 'Thunderbolt',
    UsbC: 'USB-C',
    TouchId: 'Touch ID',
    TouchBar: 'Touch Bar',
    ProMotion: 'ProMotion',
    Touchscreen: 'Touchscreen',
    Oled: 'OLED display',
    Fingerprint: 'Fingerprint reader',
    HighRefresh: 'High refresh rate',
};

export const ARCHITECTURE_NAMES: Record<string, string> = {
    M68k: 'Motorola 68k',
    PowerPC: 'PowerPC',
    X86: 'x86 (32-bit)',
    X86_64: 'x86-64',
    Arm64: 'Arm (Apple silicon, Snapdragon)',
};

// Sizes come in MB: 1 MB of RAM in 1989, 8 TB of SSD today.
export function formatSize(mb: number): string {
    if (mb >= 1024 * 1024) return `${+(mb / 1024 / 1024).toFixed(1)} TB`;
    if (mb >= 1024) return `${+(mb / 1024).toFixed(1)} GB`;
    return `${mb} MB`;
}
