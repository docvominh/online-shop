// Shipping address as Order.Api takes it (checkout, and the admin's address change).
export interface ShippingAddress {
    firstName: string;
    lastName: string;
    phone: string;
    email: string;
    address: string;
    location: string;
    country: string;
    state: string;
    postCode: string;
}

export interface StateOption {
    code: string;
    name: string;
}

// Order.Api's GET /api/countries: the countries the shop ships to.
export interface CountryOption {
    code: string;
    name: string;
    phonePrefix: string;
    states: StateOption[];
}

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
