import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../../core/auth/auth.service';
import { errorMessage } from '../form-utils';

@Component({
    selector: 'app-forgot-password',
    standalone: true,
    imports: [FormsModule],
    templateUrl: './forgot-password.component.html',
})
export class ForgotPasswordComponent {
    private readonly auth = inject(AuthService);
    email = '';
    readonly busy = signal(false);
    readonly sent = signal(false);
    readonly error = signal('');

    async submit(): Promise<void> {
        if (this.busy()) return;
        this.busy.set(true);
        this.error.set('');
        try {
            await this.auth.forgotPassword({ email: this.email });
            this.sent.set(true);
        } catch (error) {
            this.error.set(errorMessage(error, 'Unable to send the reset email. Please try again.'));
        } finally {
            this.busy.set(false);
        }
    }
}
