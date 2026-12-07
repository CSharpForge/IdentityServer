using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using IdentityServer4.Models;
using IdentityServer4.Validation;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace IdentityServer.Tests.Security;

/// <summary>
/// Regression tests for accepting tokens other than identity tokens as id_token_hint
/// (GHSA-478v-p4g7-f7g4). An access token whose audience equals a client ID must not be
/// usable to sign a user out silently and redirect them.
/// </summary>
public class IdentityTokenHintTests : IDisposable
{
    private const string Issuer = "https://idp.test";

    private readonly RSA _rsa = RSA.Create(2048);
    private readonly SigningCredentials _credentials;
    private readonly ServiceProvider _services;
    private readonly ITokenValidator _validator;

    public IdentityTokenHintTests()
    {
        _credentials = new SigningCredentials(new RsaSecurityKey(_rsa) { KeyId = "test" }, SecurityAlgorithms.RsaSha256);

        var services = new ServiceCollection().AddLogging();
        services.AddIdentityServer(options => options.IssuerUri = Issuer)
            .AddSigningCredential(_credentials)
            .AddInMemoryIdentityResources(new IdentityResource[] { new IdentityResources.OpenId() })
            .AddInMemoryApiScopes(Array.Empty<ApiScope>())
            .AddInMemoryApiResources(Array.Empty<ApiResource>())
            .AddInMemoryClients(new[]
            {
                new Client
                {
                    ClientId = "app",
                    AllowedGrantTypes = GrantTypes.Code,
                    RequireClientSecret = false,
                    RedirectUris = { "https://app.test/callback" },
                    AllowedScopes = { "openid" }
                },
                // a client whose ID equals the name of an API resource
                new Client
                {
                    ClientId = "orders",
                    AllowedGrantTypes = GrantTypes.ClientCredentials,
                    ClientSecrets = { new Secret("secret".Sha256()) }
                }
            });

        _services = services.BuildServiceProvider();
        _services.GetRequiredService<IHttpContextAccessor>().HttpContext = new DefaultHttpContext { RequestServices = _services };
        _validator = _services.GetRequiredService<ITokenValidator>();
    }

    public void Dispose()
    {
        _services.Dispose();
        _rsa.Dispose();
    }

    private string CreateJwt(string typ, params Claim[] claims)
    {
        var header = new JwtHeader(_credentials);
        if (typ != null)
        {
            header["typ"] = typ;
        }

        var payload = new JwtPayload(Issuer, null, claims, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(5));
        return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(header, payload));
    }

    [Fact]
    public async Task Identity_token_is_accepted()
    {
        var idToken = CreateJwt("JWT", new Claim("aud", "app"), new Claim("sub", "alice"));

        var result = await _validator.ValidateIdentityTokenAsync(idToken, null, false);

        Assert.False(result.IsError, result.Error);
        Assert.Equal("app", result.Client.ClientId);
    }

    [Fact]
    public async Task Access_token_with_at_jwt_type_is_rejected()
    {
        var accessToken = CreateJwt("at+jwt",
            new Claim("aud", "orders"), new Claim("client_id", "orders"), new Claim("scope", "orders.read"));

        var result = await _validator.ValidateIdentityTokenAsync(accessToken, null, false);

        Assert.True(result.IsError);
    }

    [Fact]
    public async Task Access_token_with_generic_type_is_rejected_by_client_id_claim()
    {
        // e.g. when AccessTokenJwtType has been configured as "JWT" or left empty
        var accessToken = CreateJwt("JWT",
            new Claim("aud", "orders"), new Claim("client_id", "orders"), new Claim("scope", "orders.read"));

        var result = await _validator.ValidateIdentityTokenAsync(accessToken, null, false);

        Assert.True(result.IsError);
    }

    [Fact]
    public async Task Token_without_subject_is_rejected()
    {
        var token = CreateJwt("JWT", new Claim("aud", "app"));

        var result = await _validator.ValidateIdentityTokenAsync(token, null, false);

        Assert.True(result.IsError);
    }
}
