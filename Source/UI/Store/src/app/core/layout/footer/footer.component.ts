import { ChangeDetectionStrategy, Component } from '@angular/core';
import { BUSINESS } from '@shop/shared';

@Component({
    selector: 'app-footer',
    standalone: true,
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './footer.component.html',
    styleUrl: './footer.component.scss',
})
export class FooterComponent {
    readonly business = BUSINESS;
}
