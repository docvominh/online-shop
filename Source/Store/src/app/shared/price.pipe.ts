import { Pipe, PipeTransform } from '@angular/core';

// Whole prices without cents ("$60"), others always with two decimals ("$4.70", not "$4.7").
@Pipe({ name: 'price', standalone: true })
export class PricePipe implements PipeTransform {
    transform(value: number | null | undefined): string {
        if (value == null) return '';
        const cents = Number.isInteger(value) ? 0 : 2;
        return '$' + value.toLocaleString('en-AU', { minimumFractionDigits: cents, maximumFractionDigits: cents });
    }
}
