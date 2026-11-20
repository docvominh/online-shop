import { Component } from '@angular/core';
import { BUSINESS } from '../../../shared/business';

@Component({
    selector: 'app-footer',
    standalone: true,
    templateUrl: './footer.component.html',
    styleUrl: './footer.component.scss',
})
export class FooterComponent {
    readonly business = BUSINESS;
}
