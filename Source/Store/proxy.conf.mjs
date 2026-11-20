// Dev server proxy: sends each /api path to the service that owns it, until the API gateway exists.
// The store has no login yet. To use the manager pages locally, create an admin token in Product.Api:
//   dotnet user-jwts create --name admin --claim name=admin --claim roles=Admin --output token
// and start the store with MANAGER_TOKEN=<token> pnpm start; it is added to /api/manager calls only.
const product = 'http://localhost:5065';
const managerToken = process.env.MANAGER_TOKEN;

export default {
    '/api/manager/products': { target: product, headers: managerHeaders() },
    '/api/manager/tags': { target: product, headers: managerHeaders() },
    '/api/products': { target: product },
};

function managerHeaders() {
    return managerToken ? { Authorization: `Bearer ${managerToken}` } : {};
}
