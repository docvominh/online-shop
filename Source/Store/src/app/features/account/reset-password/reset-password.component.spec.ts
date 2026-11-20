import { TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { ResetPasswordComponent } from './reset-password.component';

describe('ResetPasswordComponent', () => {
    function create(query: Record<string, string>, resetPassword: () => Promise<void> = () => Promise.resolve()) {
        const auth = jasmine.createSpyObj<AuthService>('AuthService', ['resetPassword']);
        auth.resetPassword.and.callFake(resetPassword);
        TestBed.configureTestingModule({
            imports: [ResetPasswordComponent],
            providers: [
                provideRouter([]),
                { provide: AuthService, useValue: auth },
                { provide: ActivatedRoute, useValue: { snapshot: { queryParamMap: convertToParamMap(query) } } },
            ],
        });
        const component = TestBed.createComponent(ResetPasswordComponent).componentInstance;
        component.password = component.confirmPassword = 'N3wPassw0rd!';
        return { component, auth };
    }

    it('resets the password with the code and email from the link', async () => {
        const { component, auth } = create({ email: 'a@b.c', code: 'c' });
        await component.submit();
        expect(auth.resetPassword).toHaveBeenCalledWith({ email: 'a@b.c', code: 'c', password: 'N3wPassw0rd!', confirmPassword: 'N3wPassw0rd!' });
        expect(component.reset()).toBeTrue();
    });

    it('shows the Api validation errors', async () => {
        const error = new HttpErrorResponse({ status: 400, error: { errors: { InvalidToken: ['Invalid token.'] } } });
        const { component } = create({ email: 'a@b.c', code: 'c' }, () => Promise.reject(error));
        await component.submit();
        expect(component.reset()).toBeFalse();
        expect(component.error()).toBe('Invalid token.');
    });

    it('refuses to submit without a code', async () => {
        const { component, auth } = create({ email: 'a@b.c' });
        expect(component.error()).toContain('code must be supplied');
        await component.submit();
        expect(auth.resetPassword).not.toHaveBeenCalled();
    });

    it('refuses to submit when the passwords do not match', async () => {
        const { component, auth } = create({ email: 'a@b.c', code: 'c' });
        component.confirmPassword = 'different';
        await component.submit();
        expect(auth.resetPassword).not.toHaveBeenCalled();
    });
});
