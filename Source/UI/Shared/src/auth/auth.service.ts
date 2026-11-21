import { Injectable, computed, inject, signal } from '@angular/core';
import { HttpBackend, HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Observable, firstValueFrom, timeout } from 'rxjs';
import { AuthResponse, ConfirmEmailRequest, ForgotPasswordRequest, LoginRequest, RegisterRequest, ResetPasswordRequest } from './auth.models';
import { decodeJwt } from './jwt';
import { API_BASE_URL, apiUrl } from '../http/api-url';

const REQUEST_TIMEOUT_MS = 15000;

// Every auth call gives up after REQUEST_TIMEOUT_MS, so a hung request can't block sign-in or a token refresh forever.
function send<T>(request: Observable<T>): Promise<T> {
    return firstValueFrom(request.pipe(timeout(REQUEST_TIMEOUT_MS)));
}

@Injectable({ providedIn: 'root' })
export class AuthService {
    // Bypass the auth interceptor to prevent recursive refresh requests.
    private readonly http = new HttpClient(inject(HttpBackend));
    private readonly baseUrl = inject(API_BASE_URL);
    private readonly session = signal<AuthResponse | null>(null);
    readonly user = computed(() => decodeJwt(this.session()?.accessToken ?? ''));
    readonly isAuthenticated = computed(() => this.user() !== null);
    readonly isInitializing = signal(true);
    private initialization?: Promise<void>;
    private refreshing?: Promise<void>;
    private generation = 0;

    getAccessToken(): string | null {
        return this.session()?.accessToken ?? null;
    }

    initialize(): Promise<void> {
        return (this.initialization ??= this.refresh()
            .catch(() => {})
            .finally(() => this.isInitializing.set(false)));
    }

    async login(request: LoginRequest): Promise<void> {
        await this.initialize();
        const generation = ++this.generation;
        const response = await send(this.http.post<AuthResponse>(apiUrl(this.baseUrl, '/api/auth/login'), request, { withCredentials: true }));
        if (generation === this.generation) this.accept(response);
    }

    // Registration requires email confirmation, so it does not start a session.
    register(request: RegisterRequest): Promise<void> {
        return this.post('register', request);
    }
    confirmEmail(request: ConfirmEmailRequest): Promise<void> {
        return this.post('confirm-email', request);
    }
    forgotPassword(request: ForgotPasswordRequest): Promise<void> {
        return this.post('forgot-password', request);
    }
    resetPassword(request: ResetPasswordRequest): Promise<void> {
        return this.post('reset-password', request);
    }

    private async post(path: string, request: object): Promise<void> {
        await send(this.http.post<void>(apiUrl(this.baseUrl, '/api/auth/' + path), request));
    }

    private accept(response: AuthResponse): void {
        const expires = Date.parse(response.expiresAt);
        if ((decodeJwt(response.accessToken)?.exp ?? 0) * 1000 <= Date.now() || !Number.isFinite(expires) || expires <= Date.now()) {
            throw new Error('The server returned an invalid authentication response.');
        }
        this.session.set(response);
    }

    refresh(): Promise<void> {
        if (!this.refreshing) {
            const generation = this.generation;
            this.refreshing = send(this.http.post<AuthResponse>(apiUrl(this.baseUrl, '/api/auth/refresh'), {}, { withCredentials: true }))
                .then(response => {
                    if (generation === this.generation) this.accept(response);
                })
                .catch(error => {
                    if (generation === this.generation && error instanceof HttpErrorResponse && error.status === 401) {
                        this.session.set(null);
                    }
                    throw error;
                })
                .finally(() => {
                    this.refreshing = undefined;
                });
        }
        return this.refreshing;
    }

    async getValidAccessToken(): Promise<string | null> {
        await this.initialize();
        const session = this.session();
        if (session && Date.parse(session.expiresAt) <= Date.now() + 30000) await this.refresh();
        return this.getAccessToken();
    }

    async logout(): Promise<void> {
        try {
            const token = await this.getValidAccessToken();
            await send(
                this.http.post<void>(
                    apiUrl(this.baseUrl, '/api/auth/revoke'),
                    {},
                    {
                        withCredentials: true,
                        headers: token ? { Authorization: 'Bearer ' + token } : {},
                    },
                ),
            );
        } finally {
            ++this.generation;
            this.session.set(null);
        }
    }
}
