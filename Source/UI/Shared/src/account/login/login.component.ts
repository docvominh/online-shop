import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { AuthService } from '../../auth/auth.service';
import { errorMessage, safeReturnUrl } from '../form-utils';

// Where the page's account links go, set as route data `loginLinks`. A URL starting with http opens another app (Admin
// sends "Forgot your password?" to the Store); the register link only shows when given.
export interface LoginLinks {
    forgotPasswordUrl: string;
    registerUrl?: string;
}

@Component({
    selector: 'app-login',
    standalone: true,
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [FormsModule, RouterLink],
    templateUrl: './login.component.html',
    styleUrl: './login.component.scss',
})
export class LoginComponent {
    private readonly auth = inject(AuthService);
    private readonly router = inject(Router);
    private readonly route = inject(ActivatedRoute).snapshot;
    private readonly query = this.route.queryParamMap;
    readonly links: LoginLinks = this.route.data?.['loginLinks'] ?? { forgotPasswordUrl: '/forgot-password' };
    readonly returnUrl = safeReturnUrl(this.query.get('returnUrl'));
    email = this.query.get('email') ?? '';
    password = '';
    readonly busy = signal(false);
    readonly error = signal('');

    isExternal(url: string): boolean {
        return /^https?:\/\//.test(url);
    }

    async submit(): Promise<void> {
        if (this.busy()) return;
        this.busy.set(true);
        this.error.set('');
        try {
            await this.auth.login({ email: this.email, password: this.password });
            await this.router.navigateByUrl(this.returnUrl);
        } catch (error) {
            this.error.set(
                errorMessage(
                    error,
                    error instanceof HttpErrorResponse && error.status === 401 ? 'Invalid email or password.' : 'Unable to sign in. Please try again.',
                ),
            );
        } finally {
            this.busy.set(false);
        }
    }
}
