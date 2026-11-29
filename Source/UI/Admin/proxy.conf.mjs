// Dev server proxy: sends each /api path to the service that owns it, until the API gateway exists. The browser only
// sees https://localhost:4201, so Identity.Api's refresh cookie (Secure, SameSite=Strict, Path=/api/auth) just works.
const identity = 'http://localhost:5180';
const product = 'http://localhost:5065';
const inventory = 'http://localhost:5252';
const order = 'http://localhost:5269';
const payment = 'http://localhost:5281';
// azurite, the local Blob storage emulator (compose.yaml). Images are served through the https dev server, as Chrome
// would upgrade http images on an https page and azurite has no https.
const blobs = 'http://localhost:10000';

export default {
    '/api/auth': { target: identity },
    '/api/manager/products': { target: product },
    '/api/manager/tags': { target: product },
    '/api/manager/files': { target: product },
    '/api/manager/stock': { target: inventory },
    '/api/manager/orders': { target: order },
    '/api/manager/revenue': { target: order },
    // The address form's country list.
    '/api/countries': { target: order },
    // The Health page: each service's /health/ready. The API gateway needs the same routes.
    ...Object.fromEntries(
        Object.entries({ identity, product, inventory, order, payment }).map(([name, target]) => [
            `/api/health/${name}`,
            { target, pathRewrite: { [`^/api/health/${name}$`]: '/health/ready' } },
        ]),
    ),
    // Product images (Product.Api's Storage:PublicUrl).
    '/devstoreaccount1': { target: blobs },
};
