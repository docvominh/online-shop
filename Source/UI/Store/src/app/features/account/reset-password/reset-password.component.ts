import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { AuthService, errorMessage } from '@shop/shared';

@Component({
    selector: 'app-reset-password',
    standalone: true,
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [FormsModule, RouterLink],
    templateUrl: './reset-password.component.html',
})
export class ResetPasswordComponent {
    private readonly auth = inject(AuthService);
    private readonly query = inject(ActivatedRoute).snapshot.queryParamMap;
    readonly code = this.query.get('code');
    email = this.query.get('email') ?? '';
    password = '';
    confirmPassword = '';
    readonly busy = signal(false);
    readonly reset = signal(false);
    readonly error = signal(this.code ? '' : 'A code must be supplied for password reset.');

    async submit(): Promise<void> {
        if (this.busy() || !this.code || this.password !== this.confirmPassword) return;
        this.busy.set(true);
        this.error.set('');
        try {
            await this.auth.resetPassword({ email: this.email, code: this.code, password: this.password, confirmPassword: this.confirmPassword });
            this.reset.set(true);
        } catch (error) {
            this.error.set(errorMessage(error, 'Unable to reset your password. Please try again.'));
        } finally {
            this.busy.set(false);
        }
    }
}
