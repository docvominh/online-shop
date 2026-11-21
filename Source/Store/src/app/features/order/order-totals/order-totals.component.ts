import { Component, input } from '@angular/core';
import { PricePipe } from '../../../shared/price.pipe';
import { Totals } from '../order.models';

// Price summary shown on the cart and order pages. Every order includes GST.
@Component({
    selector: 'app-order-totals',
    standalone: true,
    imports: [PricePipe],
    templateUrl: './order-totals.component.html',
    styleUrl: './order-totals.component.scss',
})
export class OrderTotalsComponent {
    readonly totals = input.required<Totals>();
}
