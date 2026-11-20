import { Injectable, inject } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { RouterStateSnapshot, TitleStrategy } from '@angular/router';
import { BUSINESS } from '../shared/business';

// Resets the title on every navigation; detail pages set their own once loaded.
@Injectable()
export class AppTitleStrategy extends TitleStrategy {
    private readonly title = inject(Title);

    override updateTitle(snapshot: RouterStateSnapshot): void {
        this.title.setTitle(this.buildTitle(snapshot) ?? BUSINESS.name);
    }
}
