import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, Router, RouterStateSnapshot, UrlTree, provideRouter } from '@angular/router';
import { signal } from '@angular/core';
import { AuthService } from './auth.service';
import { authGuard } from './auth.guard';

describe('authGuard', () => {
    function run(token: string | null, exp = Date.now() / 1000 + 600) {
        TestBed.configureTestingModule({
            providers: [
                provideRouter([]),
                {
                    provide: AuthService,
                    useValue: {
                        initialize: () => Promise.resolve(),
                        getValidAccessToken: () => Promise.resolve(token),
                        user: signal(token ? { roles: [], exp } : null),
                    },
                },
            ],
        });
        return TestBed.runInInjectionContext(() => authGuard({} as ActivatedRouteSnapshot, { url: '/manager/tags' } as RouterStateSnapshot));
    }

    it('lets a signed-in user through', async () => {
        expect(await run('token')).toBeTrue();
    });

    it('sends a guest to the login page, then back', async () => {
        const result = (await run(null)) as UrlTree;
        expect(TestBed.inject(Router).serializeUrl(result)).toBe('/login?returnUrl=%2Fmanager%2Ftags');
    });

    it('sends an expired session to the login page', async () => {
        expect(await run('token', Date.now() / 1000 - 1)).toBeInstanceOf(UrlTree);
    });
});
