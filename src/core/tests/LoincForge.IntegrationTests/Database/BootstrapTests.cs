using LoincForge.AppHost;
using Npgsql;
using Xunit;

namespace LoincForge.IntegrationTests.Database;

/// <summary>
/// What <c>deploy/postgres/init/</c> lets each role do (ADR 001, ADR 003): the runtime roles write
/// only their own service's schema, only read <c>terminology</c>, own nothing and cannot get around
/// RLS.
/// </summary>
[Collection(BootstrapCollection.Name)]
public sealed class BootstrapTests
{
    private readonly BootstrapFixture db;

    public BootstrapTests(BootstrapFixture db)
    {
        db.SkipWithoutDocker();
        this.db = db;
    }

    [Theory]
    [InlineData(DatabaseRole.AppCore)]
    [InlineData(DatabaseRole.AppAi)]
    public async Task A_runtime_role_owns_nothing(string role)
    {
        var owned = await db.ScalarAsync<long>(
            role,
            """
            SELECT (SELECT count(*) FROM pg_namespace WHERE nspowner = current_user::regrole)
                 + (SELECT count(*) FROM pg_class WHERE relowner = current_user::regrole)
                 + (SELECT count(*) FROM pg_proc WHERE proowner = current_user::regrole)
            """
        );

        Assert.Equal(0, owned);
    }

    [Theory]
    [InlineData(DatabaseRole.AppCore, Schema.Core)]
    [InlineData(DatabaseRole.AppAi, Schema.Ai)]
    public async Task A_runtime_role_reads_and_writes_the_tables_and_sequences_its_owner_creates(
        string role,
        string schema
    )
    {
        await db.ExecuteAsync(
            role,
            $"""
            INSERT INTO {schema}.{BootstrapFixture.SampleTable} DEFAULT VALUES;
            SELECT nextval('{schema}.{BootstrapFixture.SampleSequence}');
            UPDATE {schema}.{BootstrapFixture.SampleTable} SET id = id WHERE id <> 1;
            DELETE FROM {schema}.{BootstrapFixture.SampleTable} WHERE id <> 1;
            """
        );

        Assert.Equal(
            1,
            await db.ScalarAsync<long>(
                role,
                $"SELECT count(*) FROM {schema}.{BootstrapFixture.SampleTable}"
            )
        );
    }

    [Theory]
    [InlineData(DatabaseRole.AppCore)]
    [InlineData(DatabaseRole.AppAi)]
    public async Task A_runtime_role_reads_terminology(string role)
    {
        var rows = await db.ScalarAsync<long>(
            role,
            $"SELECT count(*) FROM {Schema.Terminology}.{BootstrapFixture.SampleTable}"
        );

        Assert.Equal(1, rows);
    }

    [Theory]
    [InlineData(
        DatabaseRole.AppCore,
        $"INSERT INTO {Schema.Terminology}.{BootstrapFixture.SampleTable} VALUES (2)"
    )]
    [InlineData(
        DatabaseRole.AppCore,
        $"UPDATE {Schema.Terminology}.{BootstrapFixture.SampleTable} SET id = 2"
    )]
    [InlineData(
        DatabaseRole.AppCore,
        $"DELETE FROM {Schema.Terminology}.{BootstrapFixture.SampleTable}"
    )]
    [InlineData(
        DatabaseRole.AppCore,
        $"TRUNCATE {Schema.Terminology}.{BootstrapFixture.SampleTable}"
    )]
    [InlineData(
        DatabaseRole.AppAi,
        $"INSERT INTO {Schema.Terminology}.{BootstrapFixture.SampleTable} VALUES (2)"
    )]
    [InlineData(
        DatabaseRole.AppAi,
        $"UPDATE {Schema.Terminology}.{BootstrapFixture.SampleTable} SET id = 2"
    )]
    [InlineData(
        DatabaseRole.AppAi,
        $"DELETE FROM {Schema.Terminology}.{BootstrapFixture.SampleTable}"
    )]
    [InlineData(
        DatabaseRole.AppAi,
        $"TRUNCATE {Schema.Terminology}.{BootstrapFixture.SampleTable}"
    )]
    public Task A_runtime_role_cannot_write_terminology(string role, string sql) =>
        DeniedAsync(role, sql);

    // TRUNCATE ignores RLS: a runtime role that had it could empty every tenant's rows at once.
    [Theory]
    [InlineData(DatabaseRole.AppCore, $"TRUNCATE {Schema.Core}.{BootstrapFixture.SampleTable}")]
    [InlineData(DatabaseRole.AppAi, $"TRUNCATE {Schema.Ai}.{BootstrapFixture.SampleTable}")]
    public Task A_runtime_role_cannot_truncate_its_own_tables(string role, string sql) =>
        DeniedAsync(role, sql);

    [Theory]
    [InlineData(DatabaseRole.AppCore, $"SELECT * FROM {Schema.Ai}.{BootstrapFixture.SampleTable}")]
    [InlineData(
        DatabaseRole.AppCore,
        $"INSERT INTO {Schema.Ai}.{BootstrapFixture.SampleTable} VALUES (2)"
    )]
    [InlineData(DatabaseRole.AppAi, $"SELECT * FROM {Schema.Core}.{BootstrapFixture.SampleTable}")]
    [InlineData(
        DatabaseRole.AppAi,
        $"INSERT INTO {Schema.Core}.{BootstrapFixture.SampleTable} VALUES (2)"
    )]
    public Task A_runtime_role_cannot_reach_the_other_services_schema(string role, string sql) =>
        DeniedAsync(role, sql);

    [Theory]
    [InlineData(DatabaseRole.AppCore, $"SELECT {Schema.Core}.{BootstrapFixture.SampleFunction}()")]
    [InlineData(
        DatabaseRole.AppCore,
        $"SELECT {Schema.Terminology}.{BootstrapFixture.SampleFunction}()"
    )]
    [InlineData(DatabaseRole.AppAi, $"SELECT {Schema.Ai}.{BootstrapFixture.SampleFunction}()")]
    [InlineData(
        DatabaseRole.AppAi,
        $"SELECT {Schema.Terminology}.{BootstrapFixture.SampleFunction}()"
    )]
    public Task A_runtime_role_cannot_run_a_function_nobody_granted_it(string role, string sql) =>
        DeniedAsync(role, sql);

    // Only the owners create objects: the runtime roles get no CREATE, not even in their own schema.
    [Theory]
    [InlineData(DatabaseRole.AppCore, $"CREATE TABLE {Schema.Core}.scratch (id integer)")]
    [InlineData(DatabaseRole.AppCore, $"CREATE TABLE {Schema.Terminology}.scratch (id integer)")]
    [InlineData(DatabaseRole.AppCore, "CREATE TABLE public.scratch (id integer)")]
    [InlineData(DatabaseRole.AppCore, "CREATE TEMPORARY TABLE scratch (id integer)")]
    [InlineData(DatabaseRole.AppAi, $"CREATE TABLE {Schema.Ai}.scratch (id integer)")]
    [InlineData(DatabaseRole.AppAi, $"CREATE TABLE {Schema.Terminology}.scratch (id integer)")]
    [InlineData(DatabaseRole.AppAi, "CREATE TABLE public.scratch (id integer)")]
    [InlineData(DatabaseRole.AppAi, "CREATE TEMPORARY TABLE scratch (id integer)")]
    public Task A_runtime_role_cannot_create_tables(string role, string sql) =>
        DeniedAsync(role, sql);

    [Theory]
    [InlineData(DatabaseRole.CoreOwner)]
    [InlineData(DatabaseRole.AppCore)]
    [InlineData(DatabaseRole.AiOwner)]
    [InlineData(DatabaseRole.AppAi)]
    [InlineData(DatabaseRole.TerminologyLoader)]
    public async Task The_bootstrap_stops_when_a_password_is_empty(string role)
    {
        var variable = DatabaseBootstrap.PasswordVariable(role);

        var result = await db.ExecAsync([
            "sh",
            "-c",
            $"{variable}= sh {BootstrapFixture.InitScript}",
        ]);

        Assert.NotEqual(0, result.ExitCode);
        Assert.Contains(variable, result.Stderr);
    }

    [Fact]
    public async Task A_failed_bootstrap_statement_keeps_the_passwords_out_of_the_server_log()
    {
        // A second run fails on its first CREATE ROLE, because the roles already exist. The server
        // logs every statement (BootstrapFixture), so only the script's own settings keep them out.
        var rerun = await db.ExecAsync(["sh", BootstrapFixture.InitScript]);
        var log = await db.ServerLogAsync();

        // First, so no later failure prints a log that holds a password; and not
        // Assert.DoesNotContain, whose failure message would print the passwords.
        Assert.False(db.Passwords.Any(log.Contains), "A role password is in the server log.");
        Assert.NotEqual(0, rerun.ExitCode);
        Assert.Contains($"role \"{DatabaseRole.CoreOwner}\" already exists", rerun.Stderr);
        Assert.Contains("already exists", log);
    }

    private async Task DeniedAsync(string role, string sql)
    {
        var error = await Assert.ThrowsAsync<PostgresException>(() => db.ExecuteAsync(role, sql));

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
    }
}
