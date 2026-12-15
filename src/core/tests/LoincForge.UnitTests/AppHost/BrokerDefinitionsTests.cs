using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using LoincForge.AppHost;
using Xunit;

namespace LoincForge.UnitTests.AppHost;

/// <summary>
/// How the AppHost completes <c>deploy/rabbitmq/definitions.json</c> before the broker imports it.
/// </summary>
public sealed class BrokerDefinitionsTests
{
    private const string CorePassword = "core-password-of-the-test";
    private const string AiPassword = "ai-password-of-the-test";
    private const string AdminUser = "admin-of-the-test";
    private const string AdminPassword = "admin-password-of-the-test";

    private static readonly string Definitions = File.ReadAllText(
        Path.Combine(AppContext.BaseDirectory, "rabbitmq", BrokerDefinitions.FileName)
    );

    [Fact]
    public void Each_service_user_gets_a_RabbitMQ_SHA_256_hash_of_its_password()
    {
        var users = Complete()["users"]!.AsArray();

        AssertHashOf(CorePassword, User(users, BrokerDefinitions.CoreUser));
        AssertHashOf(AiPassword, User(users, BrokerDefinitions.AiUser));
    }

    [Fact]
    public void An_administrator_with_every_permission_is_added_and_the_service_permissions_stay()
    {
        var root = Complete();

        var admin = User(root["users"]!.AsArray(), AdminUser);
        AssertHashOf(AdminPassword, admin);
        Assert.Equal("administrator", (string?)admin["tags"]![0]);
        var permissions = root["permissions"]!.AsArray();
        var adminPermission = permissions.Single(p => (string?)p!["user"] == AdminUser)!;
        Assert.Equal(".*", (string?)adminPermission["configure"]);
        Assert.Equal(".*", (string?)adminPermission["write"]);
        Assert.Equal(".*", (string?)adminPermission["read"]);
        Assert.All(permissions.Where(p => (string?)p!["user"] != AdminUser), p =>
            Assert.Equal("^$", (string?)p!["configure"])
        );
    }

    [Fact]
    public void Definitions_without_a_service_user_are_refused()
    {
        var root = JsonNode.Parse(Definitions)!.AsObject();
        var users = root["users"]!.AsArray();
        users.Remove(User(users, BrokerDefinitions.AiUser));

        var error = Assert.Throws<InvalidOperationException>(() =>
            BrokerDefinitions.Complete(
                root.ToJsonString(),
                CorePassword,
                AiPassword,
                AdminUser,
                AdminPassword
            )
        );

        Assert.Contains(BrokerDefinitions.AiUser, error.Message);
    }

    private static JsonObject Complete() =>
        JsonNode
            .Parse(
                BrokerDefinitions.Complete(
                    Definitions,
                    CorePassword,
                    AiPassword,
                    AdminUser,
                    AdminPassword
                )
            )!
            .AsObject();

    private static JsonNode User(JsonArray users, string name) =>
        users.Single(user => (string?)user!["name"] == name)!;

    /// <summary>
    /// RabbitMQ's rabbit_password_hashing_sha256: base64 of a 4-byte salt followed by the SHA-256 of
    /// the salt and the UTF-8 password.
    /// </summary>
    private static void AssertHashOf(string password, JsonNode user)
    {
        Assert.Equal("rabbit_password_hashing_sha256", (string?)user["hashing_algorithm"]);
        var stored = Convert.FromBase64String((string)user["password_hash"]!);
        var salt = stored[..4];
        Assert.Equal(SHA256.HashData([.. salt, .. Encoding.UTF8.GetBytes(password)]), stored[4..]);
    }
}
