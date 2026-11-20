import { PricePipe } from './price.pipe';

describe('PricePipe', () => {
    const pipe = new PricePipe();

    it('shows whole prices without cents', () => {
        expect(pipe.transform(12)).toBe('$12');
        expect(pipe.transform(1200)).toBe('$1,200');
        expect(pipe.transform(0)).toBe('$0');
    });
    it('always shows two decimals otherwise', () => {
        expect(pipe.transform(4.7)).toBe('$4.70');
        expect(pipe.transform(1234.5)).toBe('$1,234.50');
        expect(pipe.transform(0.456)).toBe('$0.46');
        expect(pipe.transform(2.999)).toBe('$3.00');
    });
    it('renders nothing for a missing price', () => {
        expect(pipe.transform(null)).toBe('');
        expect(pipe.transform(undefined)).toBe('');
    });
});
