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
    // Units available now: only in a quote (null on a placed order). A line asking for more can't be checked out.
    available?: number | null;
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

// The checkout saga's state: Submitted → AwaitingPayment → Paid, or Rejected (out of stock) / Cancelled (not paid).
// A paid order then becomes Shipped (with a tracking number) and Done, as the shop records them.
export type OrderStatus = 'Submitted' | 'AwaitingPayment' | 'Paid' | 'Shipped' | 'Done' | 'Rejected' | 'Cancelled';

export interface OrderDetail extends Totals {
    orderId: string;
    // Short number to quote to the shop.
    orderNumber: number;
    status: OrderStatus;
    trackingNumber: string | null;
    // Stripe Checkout page, while the order is AwaitingPayment.
    paymentUrl: string | null;
    failureReason: string | null;
    createdOn: string;
    customer: { name: string; phone: string; email: string; shippingAddress: string };
    items: CartLine[];
}
