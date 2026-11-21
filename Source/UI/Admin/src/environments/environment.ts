export const environment = {
    // Prefix for /api calls; empty means the same origin (the dev proxy locally, the API gateway once deployed).
    apiBaseUrl: '',
    // The customer Store; the login page sends "Forgot your password?" there, where Identity's email links point.
    storeUrl: 'https://localhost:4200',
};
