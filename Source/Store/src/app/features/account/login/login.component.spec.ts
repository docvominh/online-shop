import { TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { ActivatedRoute, Router, convertToParamMap, provideRouter } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { LoginComponent } from './login.component';

describe('LoginComponent', () => {
    let login: jasmine.Spy;

    function render(returnUrl: string | null) {
        login = jasmine.createSpy('login').and.resolveTo();
        TestBed.configureTestingModule({
            imports: [LoginComponent],
            providers: [
                provideRouter([]),
                { provide: AuthService, useValue: { login } },
                { provide: ActivatedRoute, useValue: { snapshot: { queryParamMap: convertToParamMap(returnUrl ? { returnUrl } : {}) } } },
            ],
        });
        const component = TestBed.createComponent(LoginComponent).componentInstance;
        component.email = 'admin@shop.test';
        component.password = 'Admin123!';
        return component;
    }

    it('signs in and returns to the page that asked for it', async () => {
        const component = render('/manager/products');
        const navigate = spyOn(TestBed.inject(Router), 'navigateByUrl').and.resolveTo(true);
        await component.submit();
        expect(login).toHaveBeenCalledWith({ email: 'admin@shop.test', password: 'Admin123!' });
        expect(navigate).toHaveBeenCalledWith('/manager/products');
    });

    it('never returns to another site', async () => {
        const component = render('https://evil.test');
        const navigate = spyOn(TestBed.inject(Router), 'navigateByUrl').and.resolveTo(true);
        await component.submit();
        expect(navigate).toHaveBeenCalledWith('/');
    });

    it('says the email or password is wrong on a 401', async () => {
        const component = render(null);
        login.and.rejectWith(new HttpErrorResponse({ status: 401 }));
        await component.submit();
        expect(component.error()).toBe('Invalid email or password.');
        expect(component.busy()).toBeFalse();
    });
});
