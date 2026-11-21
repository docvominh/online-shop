// Dev server proxy: sends each /api path to the service that owns it, until the API gateway exists. The browser only
// sees https://localhost:4200, so Identity.Api's refresh cookie (Secure, SameSite=Strict, Path=/api/auth) just works.
const identity = 'http://localhost:5180';
const product = 'http://localhost:5065';
const order = 'http://localhost:5269';

export default {
    '/api/auth': { target: identity },
    '/api/manager/products': { target: product },
    '/api/manager/tags': { target: product },
    '/api/products': { target: product },
    '/api/orders': { target: order },
    '/api/countries': { target: order },
};
