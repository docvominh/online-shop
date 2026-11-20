import { HttpErrorResponse } from '@angular/common/http';

// Only same-app paths, so a crafted link cannot redirect to another site.
export function safeReturnUrl(value: string | null | undefined): string {
    return value && value.startsWith('/') && !value.startsWith('//') && !value.includes('\\') ? value : '/';
}

// Joins the messages of a ValidationProblemDetails response, or returns the fallback.
export function errorMessage(error: unknown, fallback: string): string {
    if (error instanceof HttpErrorResponse && error.status === 429) return 'Too many attempts. Please wait a few minutes and try again.';
    const body = error instanceof HttpErrorResponse ? error.error : null;
    const messages = body?.errors
        ? Object.values(body.errors)
              .flat()
              .filter(value => typeof value === 'string')
        : [];
    return messages.join(' ') || fallback;
}
