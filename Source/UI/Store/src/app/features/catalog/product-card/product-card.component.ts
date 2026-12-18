import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ProductSummary } from '../catalog.models';
import { PricePipe } from '@shop/shared';

@Component({
    selector: 'app-product-card',
    standalone: true,
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [RouterLink, PricePipe],
    templateUrl: './product-card.component.html',
    styleUrl: './product-card.component.scss',
})
export class ProductCardComponent {
    readonly product = input.required<ProductSummary>();
}
