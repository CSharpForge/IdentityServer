// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using static IdentityServer4.EntityFramework.Mappers.MappingHelpers;

#nullable disable

namespace IdentityServer4.EntityFramework.Mappers
{
    /// <summary>
    /// Extension methods to map to/from entity/model for API resources.
    /// </summary>
    public static class ApiResourceMappers
    {
        /// <summary>
        /// Maps an entity to a model.
        /// </summary>
        /// <param name="entity">The entity.</param>
        /// <returns></returns>
        public static Models.ApiResource ToModel(this Entities.ApiResource entity)
        {
            if (entity == null) return null;

            return new Models.ApiResource
            {
                Enabled = entity.Enabled,
                Name = entity.Name,
                DisplayName = entity.DisplayName,
                Description = entity.Description,
                ShowInDiscoveryDocument = entity.ShowInDiscoveryDocument,
                UserClaims = ToSet(entity.UserClaims, x => x.Type),
                Properties = ToDictionary(entity.Properties),
                ApiSecrets = ToSet(entity.Secrets, x => x.ToModel()),
                Scopes = ToSet(entity.Scopes, x => x.Scope),
                AllowedAccessTokenSigningAlgorithms = ToSigningAlgorithms(entity.AllowedAccessTokenSigningAlgorithms)
            };
        }

        /// <summary>
        /// Maps a model to an entity.
        /// </summary>
        /// <param name="model">The model.</param>
        /// <returns></returns>
        public static Entities.ApiResource ToEntity(this Models.ApiResource model)
        {
            if (model == null) return null;

            return new Entities.ApiResource
            {
                Enabled = model.Enabled,
                Name = model.Name,
                DisplayName = model.DisplayName,
                Description = model.Description,
                ShowInDiscoveryDocument = model.ShowInDiscoveryDocument,
                UserClaims = ToList(model.UserClaims, x => new Entities.ApiResourceClaim { Type = x }),
                Properties = ToProperties<Entities.ApiResourceProperty>(model.Properties),
                Secrets = ToList(model.ApiSecrets, ToSecretEntity<Entities.ApiResourceSecret>),
                Scopes = ToList(model.Scopes, x => new Entities.ApiResourceScope { Scope = x }),
                AllowedAccessTokenSigningAlgorithms = FromSigningAlgorithms(model.AllowedAccessTokenSigningAlgorithms)
            };
        }
    }
}
