import { HttpErrorResponse } from '@angular/common/http';
import { errorMessage, safeReturnUrl } from './form-utils';

describe('form utils', () => {
    it('keeps local return URLs', () => {
        expect(safeReturnUrl('/orders?id=1')).toBe('/orders?id=1');
    });
    it('replaces missing or external return URLs', () => {
        for (const value of [null, '', 'https://evil.test', '//evil.test', '/\\evil.test']) {
            expect(safeReturnUrl(value)).toBe('/');
        }
    });
    it('joins validation problem messages', () => {
        const error = new HttpErrorResponse({ status: 400, error: { errors: { Password: ['Too short.'], Email: ['Invalid.'] } } });
        expect(errorMessage(error, 'fallback')).toBe('Too short. Invalid.');
    });
    it('asks the user to wait when rate limited', () => {
        expect(errorMessage(new HttpErrorResponse({ status: 429 }), 'fallback')).toContain('Too many attempts');
    });
    it('falls back when there are no validation messages', () => {
        expect(errorMessage(new HttpErrorResponse({ status: 500 }), 'fallback')).toBe('fallback');
        expect(errorMessage(new Error('boom'), 'fallback')).toBe('fallback');
    });
});
