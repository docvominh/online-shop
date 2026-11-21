import { TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { Router, provideRouter } from '@angular/router';
import { AuthService } from '@shop/shared';
import { AppComponent } from './app.component';

describe('AppComponent', () => {
    function create(user: object | null) {
        const logout = jasmine.createSpy('logout').and.resolveTo();
        TestBed.configureTestingModule({
            imports: [AppComponent],
            providers: [provideRouter([]), { provide: AuthService, useValue: { user: signal(user), logout } }],
        });
        const navigate = spyOn(TestBed.inject(Router), 'navigateByUrl').and.resolveTo(true);
        return { component: TestBed.createComponent(AppComponent).componentInstance, logout, navigate };
    }

    it('signs out and returns to the sign-in page', async () => {
        const { component, logout, navigate } = create({ email: 'admin@shop.test', roles: ['Admin'] });
        await component.logout();
        expect(logout).toHaveBeenCalled();
        expect(navigate).toHaveBeenCalledWith('/login');
    });

    it('has no user to show before sign-in', () => {
        const { component } = create(null);
        expect(component.auth.user()).toBeNull();
    });
});
