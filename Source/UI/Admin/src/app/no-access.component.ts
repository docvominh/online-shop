import { ChangeDetectionStrategy, Component } from '@angular/core';

// Where adminGuard sends a signed-in user without the Admin role; the navbar's Sign out lets them switch accounts.
@Component({
    selector: 'app-no-access',
    standalone: true,
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `
        <section class="section">
            <div class="container">
                <div class="notification is-warning">Your account has no admin access. Sign out and sign in with an admin account.</div>
            </div>
        </section>
    `,
})
export class NoAccessComponent {}
