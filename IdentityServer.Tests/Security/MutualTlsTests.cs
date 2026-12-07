using System.Security.Claims;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Encodings.Web;
using IdentityServer4;
using IdentityServer4.Configuration;
using IdentityServer4.Models;
using IdentityServer4.Validation;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace IdentityServer.Tests.Security;

/// <summary>
/// Regression tests for mTLS client authentication with unvalidated or self-signed
/// certificates (GHSA-mv65-jhg4-3qh6).
/// </summary>
public class MutualTlsTests : IDisposable
{
    private const string SubjectName = "CN=client.example";

    private readonly RSA _caKey = RSA.Create(2048);
    private readonly RSA _leafKey = RSA.Create(2048);
    private readonly RSA _forgedKey = RSA.Create(2048);
    private readonly X509Certificate2 _ca;
    private readonly X509Certificate2 _caIssued;
    private readonly X509Certificate2 _selfSigned;

    public MutualTlsTests()
    {
        var caRequest = new CertificateRequest("CN=Test CA", _caKey, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        caRequest.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        _ca = caRequest.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(30));

        _caIssued = new CertificateRequest(SubjectName, _leafKey, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1)
            .Create(_ca, DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(10), new byte[] { 1, 2, 3, 4 });

        // an attacker can mint a self-signed certificate with any subject name
        _selfSigned = new CertificateRequest(SubjectName, _forgedKey, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1)
            .CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(10));
    }

    public void Dispose()
    {
        _ca.Dispose();
        _caIssued.Dispose();
        _selfSigned.Dispose();
        _caKey.Dispose();
        _leafKey.Dispose();
        _forgedKey.Dispose();
    }

    private static readonly Secret[] NameSecrets =
    {
        new Secret { Value = SubjectName, Type = IdentityServerConstants.SecretTypes.X509CertificateName }
    };

    private static ParsedSecret Parsed(X509Certificate2 certificate) => new()
    {
        Id = "mtls-client",
        Credential = certificate,
        Type = IdentityServerConstants.ParsedSecretTypes.X509Certificate
    };

    [Fact]
    public async Task Name_secret_matches_ca_issued_certificate()
    {
        var validator = new X509NameSecretValidator(NullLogger<X509NameSecretValidator>.Instance);

        var result = await validator.ValidateAsync(NameSecrets, Parsed(_caIssued));

        Assert.True(result.Success);
    }

    [Fact]
    public async Task Name_secret_does_not_match_self_signed_certificate_with_same_subject()
    {
        var validator = new X509NameSecretValidator(NullLogger<X509NameSecretValidator>.Instance);

        var result = await validator.ValidateAsync(NameSecrets, Parsed(_selfSigned));

        Assert.False(result.Success);
    }

    [Fact]
    public async Task Parser_ignores_certificate_when_certificate_scheme_is_not_registered()
    {
        var parsed = await ParseAsync(_ => { }, _selfSigned);

        Assert.Null(parsed);
    }

    [Fact]
    public async Task Parser_ignores_certificate_rejected_by_certificate_scheme()
    {
        var parsed = await ParseAsync(b => b.AddScheme<AuthenticationSchemeOptions, RejectingCertificateHandler>("Certificate", _ => { }), _selfSigned);

        Assert.Null(parsed);
    }

    [Fact]
    public async Task Parser_returns_certificate_accepted_by_certificate_scheme()
    {
        var parsed = await ParseAsync(b => b.AddScheme<AuthenticationSchemeOptions, AcceptingCertificateHandler>("Certificate", _ => { }), _caIssued);

        Assert.NotNull(parsed);
        Assert.Equal("mtls-client", parsed.Id);
        Assert.Same(_caIssued, parsed.Credential);
    }

    [Fact]
    public async Task Parser_honors_custom_certificate_scheme_name()
    {
        var options = new IdentityServerOptions();
        options.MutualTls.ClientCertificateAuthenticationScheme = "x509";

        var parsed = await ParseAsync(b => b.AddScheme<AuthenticationSchemeOptions, AcceptingCertificateHandler>("x509", _ => { }), _caIssued, options);

        Assert.NotNull(parsed);
    }

    private static async Task<ParsedSecret> ParseAsync(Action<AuthenticationBuilder> configure, X509Certificate2 certificate, IdentityServerOptions options = null)
    {
        var services = new ServiceCollection().AddLogging();
        configure(services.AddAuthentication());

        var context = new DefaultHttpContext { RequestServices = services.BuildServiceProvider() };
        context.Request.Method = "POST";
        context.Request.ContentType = "application/x-www-form-urlencoded";
        context.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes("client_id=mtls-client"));
        context.Connection.ClientCertificate = certificate;

        var parser = new MutualTlsSecretParser(options ?? new IdentityServerOptions(), NullLogger<MutualTlsSecretParser>.Instance);
        return await parser.ParseAsync(context);
    }

    private sealed class AcceptingCertificateHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync() =>
            Task.FromResult(AuthenticateResult.Success(
                new AuthenticationTicket(new ClaimsPrincipal(new ClaimsIdentity("certificate")), Scheme.Name)));
    }

    private sealed class RejectingCertificateHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync() =>
            Task.FromResult(AuthenticateResult.Fail("certificate is not trusted"));
    }
}
