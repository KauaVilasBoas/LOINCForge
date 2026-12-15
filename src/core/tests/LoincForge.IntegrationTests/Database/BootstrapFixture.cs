using System.Security.Cryptography;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace LoincForge.IntegrationTests.Database;

/// <summary>
/// One PostgreSQL container for every database test, bootstrapped by the real
/// <c>deploy/postgres/init/</c> with passwords made for this run. Each schema owner then creates one
/// table and one function, the way a migration or the LOINC loader will, so the tests can check
/// what the runtime roles may do with them. Tests connect as the real roles, never as the
/// superuser. Without Docker the tests fail; <see cref="SkipVariable"/> set to 1 skips them
/// instead, and a skipped run does not count as done. CI refuses that variable.
/// </summary>
public sealed class BootstrapFixture : IAsyncLifetime
{
    /// <summary>The explicit opt-out that skips these tests on a machine without Docker.</summary>
    public const string SkipVariable = "LOINCFORGE_SKIP_DOCKER_TESTS";

    /// <summary>The image the AppHost runs.</summary>
    public const string Image = "pgvector/pgvector:1.0.0-pg18";

    public const string Database = "loincforge";

    public const string InitScript = "/docker-entrypoint-initdb.d/01-roles-and-schemas.sh";

    /// <summary>
    /// A table and a function each schema owner creates after the bootstrap. The table's <c>serial</c>
    /// key gives it a sequence (<c>sample_id_seq</c>) that a runtime role needs <c>USAGE</c> on to insert;
    /// an identity column would not, so it could not prove the sequence grant.
    /// </summary>
    public const string SampleTable = "sample";

    public const string SampleFunction = "sample_function";

    public const string SampleSequence = $"{SampleTable}_id_seq";

    /// <summary>Every role the bootstrap creates, as <c>deploy/postgres/README.md</c> lists them.</summary>
    public static readonly string[] Roles =
    [
        Role.CoreOwner,
        Role.AppCore,
        Role.AiOwner,
        Role.AppAi,
        Role.TerminologyLoader,
    ];

    private readonly Dictionary<string, string> passwords = Roles.ToDictionary(
        role => role,
        _ => RandomPassword()
    );
    private PostgreSqlContainer? container;
    private string? skipReason;

    private static bool SkipRequested => Environment.GetEnvironmentVariable(SkipVariable) == "1";

    public async ValueTask InitializeAsync()
    {
        if (SkipRequested && Environment.GetEnvironmentVariable("CI") is not null)
        {
            throw new InvalidOperationException(
                $"{SkipVariable}=1 is set in CI, where the database tests must run: unset it."
            );
        }

        try
        {
            container = new PostgreSqlBuilder(Image)
                .WithDatabase(Database)
                .WithUsername("postgres")
                .WithPassword(RandomPassword())
                .WithEnvironment(
                    passwords.ToDictionary(pair => PasswordVariable(pair.Key), pair => pair.Value)
                )
                .WithResourceMapping(
                    DirectoryPath.Of(Path.Combine(AppContext.BaseDirectory, "postgres-init")),
                    DirectoryPath.Of("/docker-entrypoint-initdb.d/")
                )
                // A server that logs every statement, as an operator may set one: the bootstrap
                // must keep its passwords out of the log anyway.
                .WithCommand("-c", "log_statement=all", "-c", "log_min_duration_statement=0")
                .Build();
            await container.StartAsync(TestContext.Current.CancellationToken);
        }
        catch (DockerUnavailableException error) when (SkipRequested)
        {
            skipReason = $"Docker is not available and {SkipVariable}=1: {error.Message}";
            return;
        }

        await CreateSampleObjectsAsync(Role.CoreOwner, Schema.Core);
        await CreateSampleObjectsAsync(Role.AiOwner, Schema.Ai);
        await CreateSampleObjectsAsync(Role.TerminologyLoader, Schema.Terminology);
    }

    /// <summary>Call first in every test (the test class constructor does).</summary>
    public void SkipWithoutDocker()
    {
        if (skipReason is not null)
        {
            Assert.Skip(skipReason);
        }
    }

    /// <summary>The environment variable that carries a role's password into the bootstrap.</summary>
    public static string PasswordVariable(string role) => $"{role.ToUpperInvariant()}_PASSWORD";

    public string ConnectionString(string role) =>
        new NpgsqlConnectionStringBuilder(container!.GetConnectionString())
        {
            Username = role,
            Password = passwords[role],
        }.ConnectionString;

    /// <summary>Every role password of this run.</summary>
    public IReadOnlyCollection<string> Passwords => passwords.Values;

    /// <summary>What the server wrote to the container's output so far.</summary>
    public async Task<string> ServerLogAsync()
    {
        var (stdout, stderr) = await container!.GetLogsAsync(
            ct: TestContext.Current.CancellationToken
        );
        return stdout + stderr;
    }

    /// <summary>Runs a command inside the container, as the image's default user.</summary>
    public Task<ExecResult> ExecAsync(IList<string> command) =>
        container!.ExecAsync(command, TestContext.Current.CancellationToken);

    public async Task ExecuteAsync(string role, string sql)
    {
        await using var connection = new NpgsqlConnection(ConnectionString(role));
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    public async Task<T> ScalarAsync<T>(string role, string sql)
    {
        await using var connection = new NpgsqlConnection(ConnectionString(role));
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        return (T)(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken))!;
    }

    /// <summary>The first column of every row the query returns.</summary>
    public async Task<List<string>> ListAsync(string role, string sql)
    {
        await using var connection = new NpgsqlConnection(ConnectionString(role));
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(
            TestContext.Current.CancellationToken
        );
        var rows = new List<string>();
        while (await reader.ReadAsync(TestContext.Current.CancellationToken))
        {
            rows.Add(reader.GetString(0));
        }
        return rows;
    }

    public async ValueTask DisposeAsync()
    {
        if (container is not null)
        {
            await container.DisposeAsync();
        }
    }

    private Task CreateSampleObjectsAsync(string owner, string schema) =>
        ExecuteAsync(
            owner,
            $"""
            CREATE TABLE {schema}.{SampleTable} (id serial PRIMARY KEY);
            INSERT INTO {schema}.{SampleTable} DEFAULT VALUES;
            CREATE FUNCTION {schema}.{SampleFunction}() RETURNS integer LANGUAGE sql AS 'SELECT 1';
            """
        );

    private static string RandomPassword() =>
        Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
}

/// <summary>The roles <c>deploy/postgres/init/</c> creates.</summary>
public static class Role
{
    public const string CoreOwner = "core_owner";
    public const string AppCore = "app_core";
    public const string AiOwner = "ai_owner";
    public const string AppAi = "app_ai";
    public const string TerminologyLoader = "terminology_loader";
}

/// <summary>The schemas <c>deploy/postgres/init/</c> creates.</summary>
public static class Schema
{
    public const string Core = "core";
    public const string Ai = "ai";
    public const string Terminology = "terminology";
}

[CollectionDefinition(Name)]
public sealed class BootstrapCollection : ICollectionFixture<BootstrapFixture>
{
    public const string Name = "bootstrap";
}
