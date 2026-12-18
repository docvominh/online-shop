import { TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { ActivatedRoute, Router, convertToParamMap, provideRouter } from '@angular/router';
import { AuthService } from '../../auth/auth.service';
import { LoginComponent } from './login.component';

describe('LoginComponent', () => {
    let login: jasmine.Spy;

    function render(returnUrl: string | null, data: object = {}) {
        login = jasmine.createSpy('login').and.resolveTo();
        TestBed.configureTestingModule({
            imports: [LoginComponent],
            providers: [
                provideRouter([]),
                { provide: AuthService, useValue: { login } },
                { provide: ActivatedRoute, useValue: { snapshot: { data, queryParamMap: convertToParamMap(returnUrl ? { returnUrl } : {}) } } },
            ],
        });
        const component = TestBed.createComponent(LoginComponent).componentInstance;
        component.email = 'admin@shop.test';
        component.password = 'Admin123!';
        return component;
    }

    it('signs in and returns to the page that asked for it', async () => {
        const component = render('/products');
        const navigate = spyOn(TestBed.inject(Router), 'navigateByUrl').and.resolveTo(true);
        await component.submit();
        expect(login).toHaveBeenCalledWith({ email: 'admin@shop.test', password: 'Admin123!' });
        expect(navigate).toHaveBeenCalledWith('/products');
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

    it("takes its links from route data, and tells another app's link apart", () => {
        const component = render(null, { loginLinks: { forgotPasswordUrl: 'https://store.test/forgot-password' } });
        expect(component.links.registerUrl).toBeUndefined();
        expect(component.isExternal(component.links.forgotPasswordUrl)).toBeTrue();
        expect(component.isExternal('/forgot-password')).toBeFalse();
    });

    it('defaults to the local forgot-password page without a register link', () => {
        const component = render(null);
        expect(component.links).toEqual({ forgotPasswordUrl: '/forgot-password' });
    });

    // With OnPush the button only follows the form when Angular marks the page for check.
    describe('sign in button', () => {
        async function renderForm() {
            TestBed.configureTestingModule({
                imports: [LoginComponent],
                providers: [
                    provideRouter([]),
                    { provide: AuthService, useValue: { login: jasmine.createSpy('login').and.resolveTo() } },
                    { provide: ActivatedRoute, useValue: { snapshot: { data: {}, queryParamMap: convertToParamMap({}) } } },
                ],
            });
            const fixture = TestBed.createComponent(LoginComponent);
            fixture.detectChanges();
            await fixture.whenStable();
            fixture.detectChanges();
            const element = fixture.nativeElement as HTMLElement;
            const type = async (selector: string, value: string) => {
                const input = element.querySelector<HTMLInputElement>(selector)!;
                input.value = value;
                input.dispatchEvent(new Event('input'));
                await fixture.whenStable();
                fixture.detectChanges();
            };
            return { button: element.querySelector<HTMLButtonElement>('button[type="submit"]')!, type };
        }

        it('starts disabled while the fields are empty', async () => {
            // Arrange
            const { button } = await renderForm();

            // Act
            const disabled = button.disabled;

            // Assert
            expect(disabled).toBeTrue();
        });

        it('turns enabled once the email and password are filled', async () => {
            // Arrange
            const { button, type } = await renderForm();

            // Act
            await type('#email', 'admin@shop.test');
            await type('#password', 'Admin123!');

            // Assert
            expect(button.disabled).toBeFalse();
        });

        it('stays disabled with only the email filled', async () => {
            // Arrange
            const { button, type } = await renderForm();

            // Act
            await type('#email', 'admin@shop.test');

            // Assert
            expect(button.disabled).toBeTrue();
        });
    });
});
