// Australia Post's page for a parcel, as linked from the shipping email (Order.Api's OrderShippedConsumer).
export function trackingUrl(trackingNumber: string): string {
    return `https://auspost.com.au/mypost/track/details/${encodeURIComponent(trackingNumber)}`;
}
