import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CountryOption, ShippingAddress } from './address.models';
import { CountryService } from './country.service';

// Shipping address fields (Store checkout, Admin order page); edits the given object in place. Place it inside the
// page's <form>.
@Component({
    selector: 'app-address-form',
    standalone: true,
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [FormsModule],
    templateUrl: './address-form.component.html',
    styleUrl: './address-form.component.scss',
})
export class AddressFormComponent {
    readonly address = input.required<ShippingAddress>();
    // Server validation messages keyed by field, e.g. 'firstName'.
    readonly errors = input<Record<string, string>>({});
    readonly countries = signal<CountryOption[]>([]);

    constructor() {
        // Without the list only the country select stays empty; the server still validates the address.
        inject(CountryService)
            .countries()
            .then(countries => this.countries.set(countries))
            .catch(() => undefined);
    }

    get a(): ShippingAddress {
        return this.address();
    }

    get selectedCountry(): CountryOption | undefined {
        return this.countries().find(c => c.code === this.a.country);
    }

    changeCountry(code: string): void {
        this.a.country = code;
        this.a.state = '';
    }
}
