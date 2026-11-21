import { Routes } from '@angular/router';
import { LoginComponent, LoginLinks } from '@shop/shared';
import { RegisterComponent } from './register/register.component';
import { ConfirmEmailComponent } from './confirm-email/confirm-email.component';
import { ForgotPasswordComponent } from './forgot-password/forgot-password.component';
import { ResetPasswordComponent } from './reset-password/reset-password.component';

// Sign-in and account pages, backed by Identity.Api (/api/auth). The links in its emails point at these paths.
export default [
    {
        path: 'login',
        component: LoginComponent,
        data: { loginLinks: { forgotPasswordUrl: '/forgot-password', registerUrl: '/register' } satisfies LoginLinks },
    },
    { path: 'register', component: RegisterComponent },
    { path: 'confirm-email', component: ConfirmEmailComponent },
    { path: 'forgot-password', component: ForgotPasswordComponent },
    { path: 'reset-password', component: ResetPasswordComponent },
] satisfies Routes;
