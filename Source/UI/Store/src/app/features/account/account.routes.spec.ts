import accountRoutes from './account.routes';

describe('account routes', () => {
    it('gives every account page a browser tab title', () => {
        // Arrange
        const routes = accountRoutes;

        // Act
        const titles = Object.fromEntries(routes.map(route => [route.path, route.title]));

        // Assert
        expect(titles).toEqual({
            login: 'Sign in',
            register: 'Create account',
            'confirm-email': 'Confirm email',
            'forgot-password': 'Forgot password',
            'reset-password': 'Reset password',
        });
    });

    it('keeps the login page links when adding its title', () => {
        // Arrange
        const login = accountRoutes.find(route => route.path === 'login');

        // Act
        const links = login?.data?.['loginLinks'];

        // Assert
        expect(links).toEqual({ forgotPasswordUrl: '/forgot-password', registerUrl: '/register' });
    });
});
