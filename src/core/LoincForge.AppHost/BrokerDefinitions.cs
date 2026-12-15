using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

namespace LoincForge.AppHost;

/// <summary>
/// The broker's definitions (<c>deploy/rabbitmq/definitions.json</c>): the topology, one user per
/// service and what each may do. The file holds no password: <see cref="Complete"/> adds each
/// service user's hash and an administrator, and the broker imports the result at start
/// (<c>deploy/rabbitmq/90-loincforge.conf</c>).
/// </summary>
internal static class BrokerDefinitions
{
    public const string CoreUser = "loincforge-core";
    public const string AiUser = "loincforge-ai";

    /// <summary>Where the configuration file tells the broker to read the definitions.</summary>
    public const string Directory = "/etc/rabbitmq";

    public const string FileName = "definitions.json";

    /// <summary>The broker reads every file here; the configuration file goes in it.</summary>
    public const string ConfigDirectory = "/etc/rabbitmq/conf.d";

    public const string ConfigFileName = "90-loincforge.conf";

    private const string HashingAlgorithm = "rabbit_password_hashing_sha256";
    private const string AdministratorTag = "administrator";
    private const string VirtualHost = "/";

    /// <summary>A permission pattern that matches every resource.</summary>
    private const string Everything = ".*";
    private const int SaltBytes = 4;

    /// <summary>
    /// The definitions with each service user's password hash, plus an administrator with every
    /// permission (the AppHost's health check). A blank node that imports definitions creates no
    /// default user, so the administrator has to be in them.
    /// </summary>
    public static string Complete(
        string definitions,
        string corePassword,
        string aiPassword,
        string adminUser,
        string adminPassword
    )
    {
        var root = JsonNode.Parse(definitions)!.AsObject();
        var users = root["users"]!.AsArray();
        SetPassword(users, CoreUser, corePassword);
        SetPassword(users, AiUser, aiPassword);
        AddAdministrator(root, adminUser, adminPassword);
        return root.ToJsonString();
    }

    private static void AddAdministrator(JsonObject root, string name, string password)
    {
        root["users"]!
            .AsArray()
            .Add(
                new JsonObject
                {
                    ["name"] = name,
                    ["password_hash"] = Hash(password),
                    ["hashing_algorithm"] = HashingAlgorithm,
                    ["tags"] = new JsonArray(AdministratorTag),
                }
            );
        root["permissions"]!
            .AsArray()
            .Add(
                new JsonObject
                {
                    ["user"] = name,
                    ["vhost"] = VirtualHost,
                    ["configure"] = Everything,
                    ["write"] = Everything,
                    ["read"] = Everything,
                }
            );
    }

    private static void SetPassword(JsonArray users, string name, string password)
    {
        var user = users.SingleOrDefault(user => (string?)user?["name"] == name)
            ?? throw new InvalidOperationException($"The broker definitions have no user {name}.");
        user["password_hash"] = Hash(password);
    }

    /// <summary>
    /// RabbitMQ's SHA-256 password hash: base64 of a random 4-byte salt followed by the SHA-256 of
    /// the salt and the UTF-8 password.
    /// </summary>
    private static string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltBytes);
        var hash = SHA256.HashData([.. salt, .. Encoding.UTF8.GetBytes(password)]);
        return Convert.ToBase64String([.. salt, .. hash]);
    }
}
