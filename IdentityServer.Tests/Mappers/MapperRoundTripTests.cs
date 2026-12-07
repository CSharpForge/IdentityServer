using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using IdentityServer4.EntityFramework.Mappers;
using Entities = IdentityServer4.EntityFramework.Entities;
using Models = IdentityServer4.Models;

namespace IdentityServer.Tests.Mappers;

/// <summary>
/// The EF mappers were rewritten by hand when AutoMapper was removed. These tests make sure
/// every model property survives a model -> entity -> model round trip, so a property added
/// later without updating the mappers is caught.
/// </summary>
public class MapperRoundTripTests
{
    private static readonly JsonSerializerOptions Json = new() { ReferenceHandler = ReferenceHandler.IgnoreCycles };

    private static string Serialize(object value) => JsonSerializer.Serialize(value, Json);

    /// <summary>Sets every simple writable property to a non-default, unique value.</summary>
    private static T Populate<T>(T target)
    {
        var counter = 0;
        foreach (var property in typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance)
                     .Where(p => p.CanWrite && p.GetSetMethod() != null))
        {
            counter++;
            var type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;

            if (type == typeof(string)) property.SetValue(target, $"{property.Name}-{counter}");
            else if (type == typeof(bool)) property.SetValue(target, !(bool)(property.GetValue(target) ?? false));
            else if (type == typeof(int)) property.SetValue(target, 1000 + counter);
            else if (type == typeof(DateTime)) property.SetValue(target, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMinutes(counter));
            else if (type.IsEnum)
            {
                var values = Enum.GetValues(type);
                property.SetValue(target, values.GetValue(values.Length - 1));
            }
        }

        return target;
    }

    [Fact]
    public void Client_round_trips()
    {
        var model = Populate(new Models.Client());
        model.AllowedGrantTypes = new[] { "authorization_code", "client_credentials" };
        model.ClientSecrets = new HashSet<Models.Secret>
        {
            new("hash-1", "first", new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc)),
            new("CN=client", "second") { Type = "X509Name" }
        };
        model.RedirectUris = new HashSet<string> { "https://a.test/cb", "https://b.test/cb" };
        model.PostLogoutRedirectUris = new HashSet<string> { "https://a.test/out" };
        model.AllowedScopes = new HashSet<string> { "openid", "api" };
        model.AllowedIdentityTokenSigningAlgorithms = new HashSet<string> { "RS256", "ES256" };
        model.IdentityProviderRestrictions = new HashSet<string> { "Google" };
        model.AllowedCorsOrigins = new HashSet<string> { "https://a.test" };
        model.Claims = new HashSet<Models.ClientClaim> { new("role", "admin"), new("tenant", "t1") };
        model.Properties = new Dictionary<string, string> { ["k1"] = "v1", ["k2"] = "v2" };

        var roundTripped = model.ToEntity().ToModel();

        Assert.Equal(Serialize(model), Serialize(roundTripped));
    }

    [Fact]
    public void ApiResource_round_trips()
    {
        var model = Populate(new Models.ApiResource());
        model.ApiSecrets = new HashSet<Models.Secret> { new("hash", "description") };
        model.Scopes = new HashSet<string> { "api.read", "api.write" };
        model.UserClaims = new HashSet<string> { "role", "email" };
        model.Properties = new Dictionary<string, string> { ["key"] = "value" };
        model.AllowedAccessTokenSigningAlgorithms = new HashSet<string> { "PS256", "ES256" };

        var roundTripped = model.ToEntity().ToModel();

        Assert.Equal(Serialize(model), Serialize(roundTripped));
    }

    [Fact]
    public void ApiScope_round_trips()
    {
        var model = Populate(new Models.ApiScope());
        model.UserClaims = new HashSet<string> { "role" };
        model.Properties = new Dictionary<string, string> { ["key"] = "value" };

        var roundTripped = model.ToEntity().ToModel();

        Assert.Equal(Serialize(model), Serialize(roundTripped));
    }

    [Fact]
    public void IdentityResource_round_trips()
    {
        var model = Populate(new Models.IdentityResource());
        model.UserClaims = new HashSet<string> { "email", "email_verified" };
        model.Properties = new Dictionary<string, string> { ["key"] = "value" };

        var roundTripped = model.ToEntity().ToModel();

        Assert.Equal(Serialize(model), Serialize(roundTripped));
    }

    [Fact]
    public void PersistedGrant_round_trips_and_updates_existing_entity()
    {
        var model = Populate(new Models.PersistedGrant());

        Assert.Equal(Serialize(model), Serialize(model.ToEntity().ToModel()));

        var existing = new Entities.PersistedGrant { Key = "old", Data = "old" };
        model.UpdateEntity(existing);
        Assert.Equal(Serialize(model), Serialize(existing.ToModel()));
    }

    [Fact]
    public void Entities_with_unloaded_collections_map_to_empty_collections()
    {
        var client = new Entities.Client { ClientId = "c" }.ToModel();
        Assert.Empty(client.AllowedGrantTypes);
        Assert.Empty(client.ClientSecrets);
        Assert.Empty(client.Properties);

        var api = new Entities.ApiResource { Name = "a" }.ToModel();
        Assert.Empty(api.Scopes);
        Assert.Empty(api.ApiSecrets);
        Assert.Empty(api.AllowedAccessTokenSigningAlgorithms);
    }

    [Fact]
    public void Null_inputs_map_to_null()
    {
        Assert.Null(((Entities.Client)null).ToModel());
        Assert.Null(((Models.Client)null).ToEntity());
        Assert.Null(((Entities.ApiResource)null).ToModel());
        Assert.Null(((Entities.ApiScope)null).ToModel());
        Assert.Null(((Entities.IdentityResource)null).ToModel());
        Assert.Null(((Entities.PersistedGrant)null).ToModel());
    }

    [Fact]
    public void Signing_algorithms_are_stored_comma_separated()
    {
        var entity = new Models.Client { AllowedIdentityTokenSigningAlgorithms = new HashSet<string> { "RS256", "ES256" } }.ToEntity();
        Assert.Equal("RS256,ES256", entity.AllowedIdentityTokenSigningAlgorithms);

        var empty = new Models.Client().ToEntity();
        Assert.Null(empty.AllowedIdentityTokenSigningAlgorithms);

        var model = new Entities.Client { AllowedIdentityTokenSigningAlgorithms = " RS256,,ES256,RS256 " }.ToModel();
        Assert.Equal(new[] { "RS256", "ES256" }, model.AllowedIdentityTokenSigningAlgorithms.ToArray());
    }
}
