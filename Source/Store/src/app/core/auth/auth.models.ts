export interface LoginRequest {
    email: string;
    password: string;
}
export interface RegisterRequest {
    email: string;
    firstName: string;
    lastName?: string;
    password: string;
    confirmPassword: string;
}
export interface ConfirmEmailRequest {
    userId: string;
    code: string;
}
export interface ForgotPasswordRequest {
    email: string;
}
export interface ResetPasswordRequest {
    email: string;
    code: string;
    password: string;
    confirmPassword: string;
}
export interface AuthResponse {
    accessToken: string;
    expiresAt: string;
}
