import { Component, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CountryOption, ShippingAddress } from '../order.models';
import { OrderService } from '../order.service';

export const emptyAddress = (): ShippingAddress => ({
    firstName: '',
    lastName: '',
    phone: '',
    email: '',
    address: '',
    location: '',
    country: 'AU',
    state: '',
    postCode: '',
});

// Shipping address fields for checkout; edits the given object in place. Place it inside the page's <form>.
@Component({
    selector: 'app-address-form',
    standalone: true,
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
        inject(OrderService)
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
