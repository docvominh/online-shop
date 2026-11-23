import { trackingUrl } from './tracking';

describe('trackingUrl', () => {
    it('links to the Australia Post tracking page with the number escaped', () => {
        expect(trackingUrl('33 A/B')).toBe('https://auspost.com.au/mypost/track/details/33%20A%2FB');
    });
});
