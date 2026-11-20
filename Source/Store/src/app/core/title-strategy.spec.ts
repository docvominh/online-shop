import { Component } from '@angular/core';
import { TestBed, fakeAsync, tick } from '@angular/core/testing';
import { Title } from '@angular/platform-browser';
import { Router, TitleStrategy, provideRouter } from '@angular/router';
import { AppTitleStrategy } from './title-strategy';
import { BUSINESS } from '../shared/business';

@Component({ standalone: true, template: '' })
class BlankComponent {}

describe('AppTitleStrategy', () => {
    let router: Router;
    let title: Title;

    beforeEach(() => {
        TestBed.configureTestingModule({
            providers: [
                provideRouter([
                    { path: 'product', component: BlankComponent },
                    { path: 'titled', component: BlankComponent, title: 'Custom' },
                    { path: 'other', component: BlankComponent },
                ]),
                { provide: TitleStrategy, useClass: AppTitleStrategy },
            ],
        });
        router = TestBed.inject(Router);
        title = TestBed.inject(Title);
    });

    it('resets the title to the business name when leaving a page that changed it', fakeAsync(() => {
        router.navigateByUrl('/product');
        tick();
        title.setTitle('Some product');
        router.navigateByUrl('/other');
        tick();
        expect(title.getTitle()).toBe(BUSINESS.name);
    }));

    it('uses the route title when one is defined', fakeAsync(() => {
        router.navigateByUrl('/titled');
        tick();
        expect(title.getTitle()).toBe('Custom');
    }));
});
