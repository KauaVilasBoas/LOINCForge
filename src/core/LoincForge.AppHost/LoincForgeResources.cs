using Aspire.Hosting.Utils;

namespace LoincForge.AppHost;

/// <summary>
/// The steps of <c>AppHost.cs</c>: each adds one local resource with what it needs from
/// <c>deploy/</c>. Every password is a generated parameter, kept in the AppHost user secrets and
/// handed to the container through its environment or a file written when the container is
/// created, never through a file of the repository.
/// </summary>
internal static class LoincForgeResources
{
    /// <summary>The repository's <c>deploy/</c> folder, relative to this project.</summary>
    private const string DeployDirectory = "../../../deploy";

    /// <summary>
    /// Fixed so the token issuer (<c>http://localhost:8180/realms/loincforge</c>) stays the same
    /// across runs.
    /// </summary>
    private const int KeycloakPort = 8180;

    /// <summary>
    /// 32 letters and digits, about 190 bits: nobody guesses a generated password, and it still fits
    /// a connection string or URI unescaped.
    /// </summary>
    private const int GeneratedSecretLength = 32;

    /// <summary>
    /// Generated on the first run and kept in the AppHost user secrets, so a fresh clone needs no
    /// setup. Letters and digits only: the values go unescaped into connection strings and URIs.
    /// </summary>
    public static IResourceBuilder<ParameterResource> AddGeneratedSecret(
        this IDistributedApplicationBuilder builder,
        string name
    ) =>
        builder.AddParameter(
            name,
            new GenerateParameterDefault { MinLength = GeneratedSecretLength, Special = false },
            secret: true,
            persist: true
        );

    /// <summary>
    /// PostgreSQL with pgvector. The init script runs only on an empty data volume: it creates the
    /// roles, the three schemas and the vector extension (<c>deploy/postgres/README.md</c>).
    /// </summary>
    public static IResourceBuilder<PostgresServerResource> AddLoincForgePostgres(
        this IDistributedApplicationBuilder builder
    )
    {
        var postgres = builder
            .AddPostgres("postgres")
            .WithImage(DatabaseBootstrap.ImageName, DatabaseBootstrap.ImageTag)
            .WithInitFiles($"{DeployDirectory}/postgres/init")
            .WithEnvironment("POSTGRES_DB", DatabaseBootstrap.Database);
        // Not WithDataVolume: it mounts /var/lib/postgresql/data, and the PostgreSQL 18 image refuses
        // to start with a mount there; it keeps its data under /var/lib/postgresql/18.
        postgres.WithVolume(VolumeNameGenerator.Generate(postgres, "data"), "/var/lib/postgresql");
        foreach (var role in DatabaseBootstrap.Roles)
        {
            postgres.WithEnvironment(
                DatabaseBootstrap.PasswordVariable(role),
                builder.AddGeneratedSecret($"{role.Replace('_', '-')}-password")
            );
        }
        return postgres;
    }

    /// <summary>
    /// The broker between the core and the AI service: the alpine image, no management plugin. At
    /// every start it imports <c>deploy/rabbitmq/definitions.json</c>, completed with the password
    /// hashes, so the services declare nothing (<c>deploy/rabbitmq/README.md</c>). The administrator
    /// (rabbitmq-password) is only the AppHost's health check. The data volume keeps the users, so
    /// the generated passwords must not change.
    /// </summary>
    public static IResourceBuilder<RabbitMQServerResource> AddLoincForgeRabbitMQ(
        this IDistributedApplicationBuilder builder
    )
    {
        var adminPassword = builder.AddGeneratedSecret("rabbitmq-password");
        var corePassword = builder.AddGeneratedSecret("rabbitmq-core-password");
        var aiPassword = builder.AddGeneratedSecret("rabbitmq-ai-password");
        var deploy = Path.GetFullPath(
            Path.Combine(builder.AppHostDirectory, DeployDirectory, "rabbitmq")
        );
        // Not RabbitMQ's well-known default user name (guest).
        var adminUser = builder.AddParameter("rabbitmq-user", "loincforge-admin");
        var rabbitmq = builder
            .AddRabbitMQ("rabbitmq", userName: adminUser, password: adminPassword)
            .WithImageTag("4.3-alpine")
            .WithDataVolume();
        return rabbitmq
            .WithContainerFiles(
                BrokerDefinitions.ConfigDirectory,
                [
                    new ContainerFile
                    {
                        Name = BrokerDefinitions.ConfigFileName,
                        SourcePath = Path.Combine(deploy, BrokerDefinitions.ConfigFileName),
                    },
                ]
            )
            // Written into the container when it is created: never in the repository or in a host file
            // outside Docker (no bind mount). The broker keeps the users in its data volume.
            .WithContainerFiles(BrokerDefinitions.Directory, async (_, cancellationToken) =>
                [
                    await CompletedDefinitionsFile(
                        deploy,
                        adminUser,
                        adminPassword,
                        corePassword,
                        aiPassword,
                        cancellationToken
                    ),
                ]
            );
    }

    /// <summary>
    /// <c>deploy/rabbitmq/definitions.json</c> with each service user's hash and the administrator,
    /// as the broker imports it.
    /// </summary>
    private static async Task<ContainerFile> CompletedDefinitionsFile(
        string deploy,
        IResourceBuilder<ParameterResource> adminUser,
        IResourceBuilder<ParameterResource> adminPassword,
        IResourceBuilder<ParameterResource> corePassword,
        IResourceBuilder<ParameterResource> aiPassword,
        CancellationToken cancellationToken
    ) =>
        new()
        {
            Name = BrokerDefinitions.FileName,
            Contents = BrokerDefinitions.Complete(
                await File.ReadAllTextAsync(
                    Path.Combine(deploy, BrokerDefinitions.FileName),
                    cancellationToken
                ),
                await ValueOf(corePassword, cancellationToken),
                await ValueOf(aiPassword, cancellationToken),
                await ValueOf(adminUser, cancellationToken),
                await ValueOf(adminPassword, cancellationToken)
            ),
        };

    /// <summary>
    /// Keycloak with the dev realm (<c>deploy/keycloak/README.md</c>), imported on every start, no
    /// data volume. Plain http, even when the dev certificate is trusted, so the issuer the API
    /// expects does not change.
    /// </summary>
    public static IResourceBuilder<KeycloakResource> AddLoincForgeKeycloak(
        this IDistributedApplicationBuilder builder
    )
    {
        // The issuer stays http://localhost:8180/realms/loincforge whatever host name a client uses
        // (127.0.0.1 would otherwise give a different issuer, which the API would reject).
        var hostname = $"http://localhost:{KeycloakPort}";
        var keycloak = builder
            .AddKeycloak("keycloak", port: KeycloakPort)
            .WithEnvironment("KC_HOSTNAME", hostname);
        // WithoutHttpsCertificate is still marked for evaluation (ASPIRECERTIFICATES001).
#pragma warning disable ASPIRECERTIFICATES001
        keycloak.WithoutHttpsCertificate();
#pragma warning restore ASPIRECERTIFICATES001
        return keycloak.WithRealmImport($"{DeployDirectory}/keycloak/loincforge-realm.json");
    }

    private static async Task<string> ValueOf(
        IResourceBuilder<ParameterResource> parameter,
        CancellationToken cancellationToken
    ) =>
        await parameter.Resource.GetValueAsync(cancellationToken)
        ?? throw new InvalidOperationException(
            $"The parameter {parameter.Resource.Name} is empty."
        );
}
