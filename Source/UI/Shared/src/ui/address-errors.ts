import { HttpErrorResponse } from '@angular/common/http';

export interface AddressErrors {
    // Keyed by address field, e.g. 'firstName'.
    fields: Record<string, string>;
    // Messages that do not belong to an address field.
    general: string[];
}

// Splits a ValidationProblemDetails response; address keys are optionally nested, e.g. 'Customer.FirstName'.
export function addressErrors(error: unknown, prefix = ''): AddressErrors {
    const errors: Record<string, string[]> = error instanceof HttpErrorResponse && error.status === 400 ? (error.error?.errors ?? {}) : {};
    const result: AddressErrors = { fields: {}, general: [] };
    for (const [key, messages] of Object.entries(errors)) {
        const field = key.startsWith(prefix) ? key.slice(prefix.length) : '';
        if (/^\w+$/.test(field)) result.fields[field[0].toLowerCase() + field.slice(1)] = messages[0];
        else result.general.push(...messages);
    }
    return result;
}
