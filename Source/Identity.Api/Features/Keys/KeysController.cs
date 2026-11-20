using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Identity.Api.Features.Keys;

// Just enough OpenID Connect discovery for JwtBearer: services set Authority to Jwt:Issuer and fetch the public key here.
[ApiController]
[Route(".well-known")]
public sealed class KeysController(SigningKey signingKey, IOptions<JwtOptions> options) : ControllerBase
{
    [HttpGet("openid-configuration")]
    public object Configuration()
    {
        var issuer = options.Value.Issuer.TrimEnd('/');

        return new Dictionary<string, object>
        {
            ["issuer"] = issuer,
            ["jwks_uri"] = $"{issuer}/.well-known/jwks.json",
            ["id_token_signing_alg_values_supported"] = new[] { signingKey.PublicKey.Alg }
        };
    }

    [HttpGet("jwks.json")]
    public object Keys() => new { keys = new[] { signingKey.PublicKey } };
}
