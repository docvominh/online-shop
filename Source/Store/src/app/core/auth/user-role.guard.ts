import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth.service';

const roleGuard =
    (role: string): CanActivateFn =>
    async () => {
        const auth = inject(AuthService);
        const router = inject(Router);
        await auth.initialize();
        if (auth.user()?.roles?.includes(role)) return true;
        return router.createUrlTree(['/']);
    };

export const adminGuard = roleGuard('Admin');
