import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { AuthService, errorMessage, safeReturnUrl } from '@shop/shared';

@Component({
    selector: 'app-register',
    standalone: true,
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [FormsModule, RouterLink],
    templateUrl: './register.component.html',
})
export class RegisterComponent {
    private readonly auth = inject(AuthService);
    readonly returnUrl = safeReturnUrl(inject(ActivatedRoute).snapshot.queryParamMap.get('returnUrl'));
    email = '';
    firstName = '';
    lastName = '';
    password = '';
    confirmPassword = '';
    readonly busy = signal(false);
    readonly registered = signal(false);
    readonly error = signal('');

    async submit(): Promise<void> {
        if (this.busy() || this.password !== this.confirmPassword) return;
        this.busy.set(true);
        this.error.set('');
        try {
            await this.auth.register({
                email: this.email,
                firstName: this.firstName,
                lastName: this.lastName,
                password: this.password,
                confirmPassword: this.confirmPassword,
            });
            this.registered.set(true);
        } catch (error) {
            this.error.set(errorMessage(error, 'Unable to create your account. Please try again.'));
        } finally {
            this.busy.set(false);
        }
    }
}
