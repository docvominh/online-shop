import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { AuthService } from '../../../core/auth/auth.service';
import { errorMessage, safeReturnUrl } from '../form-utils';

@Component({
    selector: 'app-login',
    standalone: true,
    imports: [FormsModule, RouterLink],
    templateUrl: './login.component.html',
    styleUrl: './login.component.scss',
})
export class LoginComponent {
    private readonly auth = inject(AuthService);
    private readonly router = inject(Router);
    private readonly query = inject(ActivatedRoute).snapshot.queryParamMap;
    readonly returnUrl = safeReturnUrl(this.query.get('returnUrl'));
    email = this.query.get('email') ?? '';
    password = '';
    readonly busy = signal(false);
    readonly error = signal('');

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
