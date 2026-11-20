import { HttpErrorResponse } from '@angular/common/http';
import { addressErrors } from './address-errors';

describe('addressErrors', () => {
    const problem = (errors: Record<string, string[]>) => new HttpErrorResponse({ status: 400, error: { errors } });

    it('maps nested address keys to fields and keeps the rest as general messages', () => {
        expect(addressErrors(problem({ 'Customer.FirstName': ['Required'], 'Customer.PostCode': ['Bad'], Items: ['Gone'] }), 'Customer.')).toEqual({
            fields: { firstName: 'Required', postCode: 'Bad' },
            general: ['Gone'],
        });
    });

    it('maps top-level address keys without a prefix', () => {
        expect(addressErrors(problem({ State: ['Wrong state'] })).fields).toEqual({ state: 'Wrong state' });
    });

    it('returns nothing for errors that are not validation problems', () => {
        expect(addressErrors(new HttpErrorResponse({ status: 500 }))).toEqual({ fields: {}, general: [] });
        expect(addressErrors(new Error('boom'))).toEqual({ fields: {}, general: [] });
    });
});
