using System.Text.Json.Nodes;
using Xunit;

namespace LoincForge.UnitTests.Deploy;

/// <summary>
/// What <c>deploy/keycloak/loincforge-realm.json</c> promises about <c>tenant_id</c>, the claim the core
/// takes the tenant from (ADR 003).
/// </summary>
public sealed class KeycloakRealmTests
{
    private const string LowercaseUuid =
        "^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$";

    private static readonly JsonObject Realm = JsonNode
        .Parse(
            File.ReadAllText(
                Path.Combine(AppContext.BaseDirectory, "keycloak", "loincforge-realm.json")
            )
        )!
        .AsObject();

    [Fact]
    public void Only_an_admin_sets_tenant_id_and_only_as_one_lowercase_UUID()
    {
        var tenantId = TenantIdAttribute();

        Assert.Equal(LowercaseUuid, (string?)tenantId["validations"]!["pattern"]!["pattern"]);
        Assert.Equal(["admin"], Strings(tenantId["permissions"]!["view"]!));
        Assert.Equal(["admin"], Strings(tenantId["permissions"]!["edit"]!));
        Assert.False((bool)tenantId["multivalued"]!);
    }

    [Fact]
    public void Every_demo_user_has_a_tenant_id_the_profile_accepts()
    {
        var users = Realm["users"]!.AsArray();

        Assert.NotEmpty(users);
        Assert.All(users, user =>
            Assert.Matches(
                LowercaseUuid,
                (string)user!["attributes"]!["tenant_id"]!.AsArray().Single()!
            )
        );
    }

    /// <summary>The declarative user profile is a JSON string inside the realm's components.</summary>
    private static JsonNode TenantIdAttribute()
    {
        var profile = JsonNode.Parse(
            (string)
                Realm["components"]!["org.keycloak.userprofile.UserProfileProvider"]![0]![
                    "config"
                ]!["kc.user.profile.config"]![0]!
        )!;
        return profile["attributes"]!
            .AsArray()
            .Single(attribute => (string?)attribute!["name"] == "tenant_id")!;
    }

    private static string?[] Strings(JsonNode array) =>
        [.. array.AsArray().Select(item => (string?)item)];
}
