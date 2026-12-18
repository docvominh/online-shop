import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PricePipe } from '@shop/shared';
import { CartLine } from '../order.models';

// Read-only list of ordered products, shown on the order page.
@Component({
    selector: 'app-order-lines',
    standalone: true,
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [RouterLink, PricePipe],
    templateUrl: './order-lines.component.html',
    styleUrl: './order-lines.component.scss',
})
export class OrderLinesComponent {
    readonly items = input.required<CartLine[]>();
}
