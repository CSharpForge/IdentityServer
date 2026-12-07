// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.


using System;
using System.Collections.Generic;
using System.Linq;

#nullable disable

namespace IdentityServer4.EntityFramework.Mappers
{
    /// <summary>
    /// Shared helpers for the hand-written entity/model mappers.
    /// </summary>
    internal static class MappingHelpers
    {
        /// <summary>
        /// Converts a comma separated list of signing algorithms (entity form) into a set (model form).
        /// </summary>
        public static ICollection<string> ToSigningAlgorithms(string value)
        {
            var list = new HashSet<string>();
            if (!String.IsNullOrWhiteSpace(value))
            {
                foreach (var item in value.Trim().Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    list.Add(item);
                }
            }

            return list;
        }

        /// <summary>
        /// Converts a set of signing algorithms (model form) into a comma separated list (entity form).
        /// </summary>
        public static string FromSigningAlgorithms(ICollection<string> value)
        {
            if (value == null || !value.Any())
            {
                return null;
            }

            return String.Join(",", value);
        }

        /// <summary>
        /// Maps an entity collection into a model set; a missing (not loaded) collection becomes empty.
        /// </summary>
        public static HashSet<TModel> ToSet<TEntity, TModel>(IEnumerable<TEntity> source, Func<TEntity, TModel> map)
        {
            return source == null ? new HashSet<TModel>() : new HashSet<TModel>(source.Where(x => x != null).Select(map));
        }

        /// <summary>
        /// Maps a model collection into an entity list; a missing collection becomes empty.
        /// </summary>
        public static List<TEntity> ToList<TModel, TEntity>(IEnumerable<TModel> source, Func<TModel, TEntity> map)
        {
            return source == null ? new List<TEntity>() : source.Select(map).ToList();
        }

        /// <summary>
        /// Maps key/value property entities into a model dictionary.
        /// </summary>
        public static Dictionary<string, string> ToDictionary<TEntity>(IEnumerable<TEntity> source)
            where TEntity : Entities.Property
        {
            var result = new Dictionary<string, string>();
            if (source != null)
            {
                foreach (var property in source.Where(x => x?.Key != null))
                {
                    result[property.Key] = property.Value;
                }
            }

            return result;
        }

        /// <summary>
        /// Maps a model dictionary into key/value property entities.
        /// </summary>
        public static List<TEntity> ToProperties<TEntity>(IDictionary<string, string> source)
            where TEntity : Entities.Property, new()
        {
            return source == null
                ? new List<TEntity>()
                : source.Select(x => new TEntity { Key = x.Key, Value = x.Value }).ToList();
        }

        /// <summary>
        /// Maps a secret entity into a secret model.
        /// </summary>
        public static Models.Secret ToModel(this Entities.Secret entity)
        {
            return new Models.Secret
            {
                Description = entity.Description,
                Value = entity.Value,
                Expiration = entity.Expiration,
                Type = entity.Type
            };
        }

        /// <summary>
        /// Maps a secret model into a new secret entity of the requested type.
        /// </summary>
        public static TEntity ToSecretEntity<TEntity>(Models.Secret model)
            where TEntity : Entities.Secret, new()
        {
            return new TEntity
            {
                Description = model.Description,
                Value = model.Value,
                Expiration = model.Expiration,
                Type = model.Type
            };
        }
    }
}
