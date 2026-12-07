// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System;
using System.Linq;
using System.Threading.Tasks;
using IdentityServer4.Configuration;
using IdentityServer4.Extensions;
using IdentityServer4.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace IdentityServer4.Validation
{
    /// <summary>
    /// Parses secret according to MTLS spec
    /// </summary>
    public class MutualTlsSecretParser : ISecretParser
    {
        private readonly IdentityServerOptions _options;
        private readonly ILogger<MutualTlsSecretParser> _logger;

        /// <summary>
        /// ctor
        /// </summary>
        /// <param name="options"></param>
        /// <param name="logger"></param>
        public MutualTlsSecretParser(IdentityServerOptions options, ILogger<MutualTlsSecretParser> logger)
        {
            _options = options;
            _logger = logger;
        }

        /// <summary>
        /// Name of authentication method (blank to suppress in discovery since we do special handling)
        /// </summary>
        public string AuthenticationMethod => String.Empty;

        /// <summary>
        /// Parses the HTTP context
        /// </summary>
        /// <param name="context"></param>
        /// <returns></returns>
        public async Task<ParsedSecret> ParseAsync(HttpContext context)
        {
            _logger.LogDebug("Start parsing for client id in post body");

            if (!context.Request.HasApplicationFormContentType())
            {
                _logger.LogDebug("Content type is not a form");
                return null;
            }

            var body = await context.Request.ReadFormAsync();

            if (body != null)
            {
                var id = body["client_id"].FirstOrDefault();

                // client id must be present
                if (!String.IsNullOrWhiteSpace(id))
                {
                    if (id.Length > _options.InputLengthRestrictions.ClientId)
                    {
                        _logger.LogError("Client ID exceeds maximum length.");
                        return null;
                    }
                    
                    var clientCertificate = await context.Connection.GetClientCertificateAsync();
                    
                    if (clientCertificate is null)
                    {
                        _logger.LogDebug("Client certificate not present");
                        return null;
                    }

                    // Only trust a client certificate once the certificate authentication
                    // handler has validated it (chain, revocation, allowed certificate types).
                    // The raw connection certificate may not have been validated at all, e.g. when
                    // Kestrel uses AllowAnyClientCertificate() or a proxy forwards it unchecked.
                    if (!await IsCertificateAuthenticatedAsync(context))
                    {
                        return null;
                    }

                    return new ParsedSecret
                    {
                        Id = id,
                        Credential = clientCertificate,
                        Type = IdentityServerConstants.ParsedSecretTypes.X509Certificate
                    };
                }
            }

            _logger.LogDebug("No post body found");
            return null;
        }

        private async Task<bool> IsCertificateAuthenticatedAsync(HttpContext context)
        {
            var schemeName = _options.MutualTls.ClientCertificateAuthenticationScheme;
            if (String.IsNullOrWhiteSpace(schemeName))
            {
                _logger.LogError("MutualTls.ClientCertificateAuthenticationScheme is not set; rejecting client certificate.");
                return false;
            }

            var schemes = context.RequestServices.GetRequiredService<IAuthenticationSchemeProvider>();
            if (await schemes.GetSchemeAsync(schemeName) is null)
            {
                _logger.LogError("Client certificate authentication scheme {scheme} is not registered (call AddCertificate()); rejecting client certificate.", schemeName);
                return false;
            }

            var result = await context.AuthenticateAsync(schemeName);
            if (!result.Succeeded)
            {
                _logger.LogDebug("Client certificate was not accepted by authentication scheme {scheme}: {error}", schemeName, result.Failure?.Message);
                return false;
            }

            return true;
        }
    }
}