import { ChangeDetectionStrategy, Component, OnInit, inject, input, signal } from '@angular/core';
import { ControlContainer, FormsModule, NgForm } from '@angular/forms';
import { LaptopFeature, LaptopSpecForm, ManufacturerOption, ProcessorOption, ProductLine } from '../../manager.models';
import { ManagerService } from '../../manager.service';

export const LINES: { value: ProductLine; label: string }[] = [
    { value: 'MacintoshPortable', label: 'Macintosh Portable' },
    { value: 'PowerBook', label: 'PowerBook' },
    { value: 'PowerBookDuo', label: 'PowerBook Duo' },
    { value: 'IBook', label: 'iBook' },
    { value: 'MacBook', label: 'MacBook' },
    { value: 'MacBookAir', label: 'MacBook Air' },
    { value: 'MacBookPro', label: 'MacBook Pro' },
    { value: 'MacBookNeo', label: 'MacBook Neo' },
    { value: 'Xps', label: 'XPS' },
    { value: 'Latitude', label: 'Latitude' },
    { value: 'Inspiron', label: 'Inspiron' },
    { value: 'Precision', label: 'Precision' },
    { value: 'Alienware', label: 'Alienware' },
    { value: 'Vostro', label: 'Vostro' },
    { value: 'ThinkPad', label: 'ThinkPad' },
    { value: 'Yoga', label: 'Yoga' },
    { value: 'Legion', label: 'Legion' },
    { value: 'IdeaPad', label: 'IdeaPad' },
    { value: 'ThinkBook', label: 'ThinkBook' },
    { value: 'Spectre', label: 'Spectre' },
    { value: 'Envy', label: 'Envy' },
    { value: 'Pavilion', label: 'Pavilion' },
    { value: 'Omen', label: 'Omen' },
    { value: 'EliteBook', label: 'EliteBook' },
    { value: 'ZBook', label: 'ZBook' },
    { value: 'OmniBook', label: 'OmniBook' },
    { value: 'Zenbook', label: 'Zenbook' },
    { value: 'Vivobook', label: 'Vivobook' },
    { value: 'Rog', label: 'ROG' },
    { value: 'Tuf', label: 'TUF Gaming' },
    { value: 'ProArt', label: 'ProArt' },
    { value: 'ExpertBook', label: 'ExpertBook' },
    { value: 'Swift', label: 'Swift' },
    { value: 'Aspire', label: 'Aspire' },
    { value: 'Predator', label: 'Predator' },
    { value: 'Nitro', label: 'Nitro' },
    { value: 'TravelMate', label: 'TravelMate' },
    { value: 'Titan', label: 'Titan' },
    { value: 'Raider', label: 'Raider' },
    { value: 'Stealth', label: 'Stealth' },
    { value: 'Katana', label: 'Katana' },
    { value: 'Prestige', label: 'Prestige' },
    { value: 'Modern', label: 'Modern' },
    { value: 'GalaxyBook', label: 'Galaxy Book' },
    { value: 'GalaxyBookPro', label: 'Galaxy Book Pro' },
    { value: 'GalaxyBookUltra', label: 'Galaxy Book Ultra' },
    { value: 'GalaxyBookEdge', label: 'Galaxy Book Edge' },
    { value: 'SurfaceLaptop', label: 'Surface Laptop' },
    { value: 'SurfaceLaptopGo', label: 'Surface Laptop Go' },
    { value: 'SurfaceLaptopStudio', label: 'Surface Laptop Studio' },
    { value: 'Blade', label: 'Blade' },
    { value: 'Aorus', label: 'Aorus' },
    { value: 'Aero', label: 'Aero' },
    { value: 'GigabyteGaming', label: 'Gigabyte Gaming' },
];

export const FEATURES: { value: LaptopFeature; label: string }[] = [
    { value: 'Backlit', label: 'Backlit keyboard' },
    { value: 'Retina', label: 'Retina' },
    { value: 'MagSafe', label: 'MagSafe' },
    { value: 'Thunderbolt', label: 'Thunderbolt' },
    { value: 'UsbC', label: 'USB-C' },
    { value: 'TouchId', label: 'Touch ID' },
    { value: 'TouchBar', label: 'Touch Bar' },
    { value: 'ProMotion', label: 'ProMotion' },
    { value: 'Touchscreen', label: 'Touchscreen' },
    { value: 'Oled', label: 'OLED' },
    { value: 'Fingerprint', label: 'Fingerprint reader' },
    { value: 'HighRefresh', label: 'High refresh rate' },
];

export function newLaptopSpec(): LaptopSpecForm {
    return {
        manufacturerId: '',
        processorId: '',
        productLine: 'MacBookAir',
        modelName: '',
        releaseDate: '',
        discontinuedDate: null,
        screenInches: null,
        resolutionWidth: null,
        resolutionHeight: null,
        weightKg: null,
        ramMb: null,
        storageMb: null,
        storageType: 'Ssd',
        batteryHours: null,
        colors: [],
        features: [],
    };
}

// The laptop section of the product form. Its fields join the product form (viewProviders), so a missing one keeps
// Submit disabled like any other required field.
@Component({
    selector: 'app-laptop-spec',
    standalone: true,
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [FormsModule],
    viewProviders: [{ provide: ControlContainer, useExisting: NgForm }],
    template: `
        @let s = spec();
        <div class="columns is-multiline">
            <div class="column is-6 field">
                <label class="label required" for="manufacturerId">Manufacturer</label>
                <div class="select is-fullwidth">
                    <select id="manufacturerId" name="manufacturerId" [(ngModel)]="s.manufacturerId" required>
                        @for (manufacturer of manufacturers(); track manufacturer.id) {
                            <option [value]="manufacturer.id">{{ manufacturer.name }}</option>
                        }
                    </select>
                </div>
            </div>
            <div class="column is-6 field">
                <label class="label required" for="processorId">Processor</label>
                <div class="select is-fullwidth">
                    <select id="processorId" name="processorId" [(ngModel)]="s.processorId" required>
                        @for (processor of processors(); track processor.id) {
                            <option [value]="processor.id">{{ processor.name }} ({{ processor.manufacturer }})</option>
                        }
                    </select>
                </div>
            </div>
            <div class="column is-6 field">
                <label class="label required" for="productLine">Product line</label>
                <div class="select is-fullwidth">
                    <select id="productLine" name="productLine" [(ngModel)]="s.productLine">
                        @for (line of lines; track line.value) {
                            <option [value]="line.value">{{ line.label }}</option>
                        }
                    </select>
                </div>
            </div>
            <div class="column is-6 field">
                <label class="label required" for="modelName">Model name</label>
                <input class="input" id="modelName" name="modelName" [(ngModel)]="s.modelName" required placeholder="MacBook Air (13-inch, M3, 2024)" />
            </div>
            <div class="column is-3 field">
                <label class="label required" for="releaseDate">Released</label>
                <input class="input" id="releaseDate" name="releaseDate" type="date" [(ngModel)]="s.releaseDate" required />
            </div>
            <div class="column is-3 field">
                <label class="label" for="discontinuedDate">Discontinued</label>
                <input class="input" id="discontinuedDate" name="discontinuedDate" type="date" [(ngModel)]="s.discontinuedDate" />
            </div>
            <div class="column is-2 field">
                <label class="label required" for="screenInches">Screen (in.)</label>
                <input class="input" id="screenInches" name="screenInches" type="number" step="0.1" min="1" [(ngModel)]="s.screenInches" required />
            </div>
            <div class="column is-2 field">
                <label class="label required" for="resolutionWidth">Width (px)</label>
                <input class="input" id="resolutionWidth" name="resolutionWidth" type="number" min="1" [(ngModel)]="s.resolutionWidth" required />
            </div>
            <div class="column is-2 field">
                <label class="label required" for="resolutionHeight">Height (px)</label>
                <input class="input" id="resolutionHeight" name="resolutionHeight" type="number" min="1" [(ngModel)]="s.resolutionHeight" required />
            </div>
            <div class="column is-3 field">
                <label class="label required" for="weightKg">Weight (kg)</label>
                <input class="input" id="weightKg" name="weightKg" type="number" step="0.01" min="0.1" [(ngModel)]="s.weightKg" required />
            </div>
            <div class="column is-3 field">
                <label class="label required" for="ramMb">Memory (MB)</label>
                <input class="input" id="ramMb" name="ramMb" type="number" min="1" [(ngModel)]="s.ramMb" required />
                <p class="help">8 GB = 8192</p>
            </div>
            <div class="column is-3 field">
                <label class="label required" for="storageMb">Storage (MB)</label>
                <input class="input" id="storageMb" name="storageMb" type="number" min="1" [(ngModel)]="s.storageMb" required />
                <p class="help">512 GB = 524288</p>
            </div>
            <div class="column is-3 field">
                <label class="label">Storage type</label>
                <label class="radio"><input type="radio" name="storageType" value="Ssd" [(ngModel)]="s.storageType" /> SSD</label>
                <label class="radio"><input type="radio" name="storageType" value="Hdd" [(ngModel)]="s.storageType" /> HDD</label>
            </div>
            <div class="column is-3 field">
                <label class="label" for="batteryHours">Battery (hours)</label>
                <input class="input" id="batteryHours" name="batteryHours" type="number" step="0.5" min="0.1" [(ngModel)]="s.batteryHours" />
            </div>
            <div class="column is-6 field">
                <label class="label required" for="colors">Colours</label>
                <input
                    class="input"
                    id="colors"
                    name="colors"
                    [ngModel]="colorsText"
                    (ngModelChange)="setColors($event)"
                    required
                    placeholder="Silver, Space Gray"
                />
                <p class="help">Separate with commas.</p>
            </div>
            @if (error()) {
                <p class="column is-12 help is-danger" role="alert">{{ error() }}</p>
            }
            <div class="column is-12 field">
                <label class="label">Features</label>
                @for (feature of features; track feature.value) {
                    <label class="checkbox mr-4">
                        <input type="checkbox" [checked]="s.features.includes(feature.value)" (change)="toggleFeature(feature.value)" />
                        {{ feature.label }}
                    </label>
                }
            </div>
        </div>
    `,
})
export class LaptopSpecComponent implements OnInit {
    private readonly manager = inject(ManagerService);
    readonly spec = input.required<LaptopSpecForm>();
    readonly lines = LINES;
    readonly features = FEATURES;
    readonly manufacturers = signal<ManufacturerOption[]>([]);
    readonly processors = signal<ProcessorOption[]>([]);
    readonly error = signal('');
    // Typed as text so a trailing comma survives while typing; parsed into spec.colors on every change.
    colorsText = '';

    ngOnInit(): void {
        this.colorsText = this.spec().colors.join(', ');
        this.load();
    }

    setColors(text: string): void {
        this.colorsText = text;
        this.spec().colors = text
            .split(',')
            .map(color => color.trim())
            .filter(color => color.length);
    }

    toggleFeature(feature: LaptopFeature): void {
        const spec = this.spec();
        spec.features = spec.features.includes(feature) ? spec.features.filter(f => f !== feature) : [...spec.features, feature];
    }

    private async load(): Promise<void> {
        try {
            const [manufacturers, processors] = await Promise.all([this.manager.manufacturers(), this.manager.processors()]);
            this.manufacturers.set(manufacturers);
            this.processors.set(processors);
        } catch {
            this.error.set('Unable to load manufacturers and processors.');
        }
    }
}
