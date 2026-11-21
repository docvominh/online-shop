import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth.service';

// Page a signed-in user without the role is sent to; the app that uses the guard routes it.
export const NO_ACCESS_PATH = '/no-access';

const roleGuard =
    (role: string): CanActivateFn =>
    async () => {
        const auth = inject(AuthService);
        const router = inject(Router);
        await auth.initialize();
        if (auth.user()?.roles?.includes(role)) return true;
        return router.createUrlTree([NO_ACCESS_PATH]);
    };

export const adminGuard = roleGuard('Admin');
