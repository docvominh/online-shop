import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { PricePipe } from '@shop/shared';
import { Totals } from '../order.models';

// Price summary shown on the cart and order pages. Every order includes GST.
@Component({
    selector: 'app-order-totals',
    standalone: true,
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [PricePipe],
    templateUrl: './order-totals.component.html',
    styleUrl: './order-totals.component.scss',
})
export class OrderTotalsComponent {
    readonly totals = input.required<Totals>();
}
