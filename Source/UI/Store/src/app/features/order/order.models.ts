// Shapes of Order.Api's checkout endpoints.
export interface CartLine {
    productId: string;
    friendlyUrl: string;
    name: string;
    productImage: string;
    largeItem: boolean;
    unitPrice: number;
    quantity: number;
    subtotal: number;
}

export interface Totals {
    subtotal: number;
    gstTax: number;
    shippingFee: number;
    total: number;
}

export interface CartQuote extends Totals {
    items: CartLine[];
}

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

export interface CountryOption {
    code: string;
    name: string;
    phonePrefix: string;
    states: StateOption[];
}

// The checkout saga's state: Submitted → AwaitingPayment → Paid, or Rejected (out of stock) / Cancelled (not paid).
export type OrderStatus = 'Submitted' | 'AwaitingPayment' | 'Paid' | 'Rejected' | 'Cancelled';

export interface OrderDetail extends Totals {
    orderId: string;
    status: OrderStatus;
    // Stripe Checkout page, while the order is AwaitingPayment.
    paymentUrl: string | null;
    failureReason: string | null;
    createdOn: string;
    customer: { name: string; phone: string; email: string; shippingAddress: string };
    items: CartLine[];
}
