import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { ConfirmEmailComponent } from './confirm-email.component';

describe('ConfirmEmailComponent', () => {
    function create(query: Record<string, string>, confirmEmail: () => Promise<void>) {
        const auth = jasmine.createSpyObj<AuthService>('AuthService', { confirmEmail: undefined });
        auth.confirmEmail.and.callFake(confirmEmail);
        TestBed.configureTestingModule({
            imports: [ConfirmEmailComponent],
            providers: [
                provideRouter([]),
                { provide: AuthService, useValue: auth },
                { provide: ActivatedRoute, useValue: { snapshot: { queryParamMap: convertToParamMap(query) } } },
            ],
        });
        return { component: TestBed.createComponent(ConfirmEmailComponent).componentInstance, auth };
    }

    it('confirms the email from the link', async () => {
        const { component, auth } = create({ userId: 'u', code: 'c' }, () => Promise.resolve());
        await component.ngOnInit();
        expect(auth.confirmEmail).toHaveBeenCalledWith({ userId: 'u', code: 'c' });
        expect(component.status()).toBe('confirmed');
    });

    it('fails when the Api rejects the code', async () => {
        const { component } = create({ userId: 'u', code: 'bad' }, () => Promise.reject(new Error('400')));
        await component.ngOnInit();
        expect(component.status()).toBe('failed');
    });

    it('fails without calling the Api when the link is incomplete', async () => {
        const { component, auth } = create({ userId: 'u' }, () => Promise.resolve());
        await component.ngOnInit();
        expect(auth.confirmEmail).not.toHaveBeenCalled();
        expect(component.status()).toBe('failed');
    });
});
