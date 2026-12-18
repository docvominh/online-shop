import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { HomeCategory } from '../catalog.models';
import { ProductCardComponent } from '../product-card/product-card.component';

// A category title and its product grid; used on the home and category pages.
@Component({
    selector: 'app-category-section',
    standalone: true,
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [RouterLink, ProductCardComponent],
    templateUrl: './category-section.component.html',
    styleUrl: './category-section.component.scss',
})
export class CategorySectionComponent {
    readonly category = input.required<HomeCategory>();
    // h1 when it is the page's own title.
    readonly headingLevel = input<1 | 2>(2);
    // On the home page: link to the full category when only its best sellers are shown.
    readonly viewAll = input(false);
}
