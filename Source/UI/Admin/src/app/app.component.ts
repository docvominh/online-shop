import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Router, RouterLink, RouterOutlet } from '@angular/router';
import { AuthService, ButtonLinkDirective, LoadingService } from '@shop/shared';

@Component({
    selector: 'app-root',
    standalone: true,
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [RouterOutlet, RouterLink, ButtonLinkDirective],
    template: `
        <nav class="navbar is-dark" aria-label="main navigation">
            <div class="navbar-brand">
                <a class="navbar-item has-text-weight-bold" routerLink="/">Shop admin</a>
            </div>
            @if (auth.user(); as user) {
                <div class="navbar-end is-flex">
                    <span class="navbar-item">{{ user.name || user.email }}</span>
                    <a class="navbar-item" appButtonLink (click)="logout()">
                        <i class="fa-solid fa-arrow-right-from-bracket mr-2"></i>
                        <span>Sign out</span>
                    </a>
                </div>
            }
        </nav>
        <main>
            <router-outlet />
            @if (loading()) {
                <div id="overlay"><div class="spinner"></div></div>
            }
        </main>
    `,
})
export class AppComponent {
    private readonly router = inject(Router);
    readonly auth = inject(AuthService);
    readonly loading = inject(LoadingService).loading;

    async logout(): Promise<void> {
        await this.auth.logout();
        await this.router.navigateByUrl('/login');
    }
}
