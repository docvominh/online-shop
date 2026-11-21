import { TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { ActivatedRouteSnapshot, Router, RouterStateSnapshot, UrlTree, provideRouter } from '@angular/router';
import { AuthService } from './auth.service';
import { NO_ACCESS_PATH, adminGuard } from './user-role.guard';

describe('role guards', () => {
    function run(guard: typeof adminGuard, roles: string[] | null) {
        TestBed.configureTestingModule({
            providers: [provideRouter([]), { provide: AuthService, useValue: { initialize: () => Promise.resolve(), user: signal(roles ? { roles } : null) } }],
        });
        return TestBed.runInInjectionContext(() => guard({} as ActivatedRouteSnapshot, {} as RouterStateSnapshot)) as Promise<boolean | UrlTree>;
    }

    it('lets an admin into the manager', async () => {
        expect(await run(adminGuard, ['Admin'])).toBeTrue();
    });

    it('sends a signed-in non-admin to the no-access page', async () => {
        const result = await run(adminGuard, ['User']);
        expect(TestBed.inject(Router).serializeUrl(result as UrlTree)).toBe(NO_ACCESS_PATH);
    });

    it('turns away an anonymous visitor', async () => {
        expect(await run(adminGuard, null)).toBeInstanceOf(UrlTree);
    });
});
