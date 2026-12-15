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
    [InlineData(Role.AppCore)]
    [InlineData(Role.AppAi)]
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
    [InlineData(Role.AppCore, Schema.Core)]
    [InlineData(Role.AppAi, Schema.Ai)]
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
    [InlineData(Role.AppCore)]
    [InlineData(Role.AppAi)]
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
        Role.AppCore,
        $"INSERT INTO {Schema.Terminology}.{BootstrapFixture.SampleTable} VALUES (2)"
    )]
    [InlineData(
        Role.AppCore,
        $"UPDATE {Schema.Terminology}.{BootstrapFixture.SampleTable} SET id = 2"
    )]
    [InlineData(Role.AppCore, $"DELETE FROM {Schema.Terminology}.{BootstrapFixture.SampleTable}")]
    [InlineData(Role.AppCore, $"TRUNCATE {Schema.Terminology}.{BootstrapFixture.SampleTable}")]
    [InlineData(
        Role.AppAi,
        $"INSERT INTO {Schema.Terminology}.{BootstrapFixture.SampleTable} VALUES (2)"
    )]
    [InlineData(
        Role.AppAi,
        $"UPDATE {Schema.Terminology}.{BootstrapFixture.SampleTable} SET id = 2"
    )]
    [InlineData(Role.AppAi, $"DELETE FROM {Schema.Terminology}.{BootstrapFixture.SampleTable}")]
    [InlineData(Role.AppAi, $"TRUNCATE {Schema.Terminology}.{BootstrapFixture.SampleTable}")]
    public Task A_runtime_role_cannot_write_terminology(string role, string sql) =>
        DeniedAsync(role, sql);

    // TRUNCATE ignores RLS: a runtime role that had it could empty every tenant's rows at once.
    [Theory]
    [InlineData(Role.AppCore, $"TRUNCATE {Schema.Core}.{BootstrapFixture.SampleTable}")]
    [InlineData(Role.AppAi, $"TRUNCATE {Schema.Ai}.{BootstrapFixture.SampleTable}")]
    public Task A_runtime_role_cannot_truncate_its_own_tables(string role, string sql) =>
        DeniedAsync(role, sql);

    [Theory]
    [InlineData(Role.AppCore, $"SELECT * FROM {Schema.Ai}.{BootstrapFixture.SampleTable}")]
    [InlineData(Role.AppCore, $"INSERT INTO {Schema.Ai}.{BootstrapFixture.SampleTable} VALUES (2)")]
    [InlineData(Role.AppAi, $"SELECT * FROM {Schema.Core}.{BootstrapFixture.SampleTable}")]
    [InlineData(Role.AppAi, $"INSERT INTO {Schema.Core}.{BootstrapFixture.SampleTable} VALUES (2)")]
    public Task A_runtime_role_cannot_reach_the_other_services_schema(string role, string sql) =>
        DeniedAsync(role, sql);

    [Theory]
    [InlineData(Role.AppCore, $"SELECT {Schema.Core}.{BootstrapFixture.SampleFunction}()")]
    [InlineData(Role.AppCore, $"SELECT {Schema.Terminology}.{BootstrapFixture.SampleFunction}()")]
    [InlineData(Role.AppAi, $"SELECT {Schema.Ai}.{BootstrapFixture.SampleFunction}()")]
    [InlineData(Role.AppAi, $"SELECT {Schema.Terminology}.{BootstrapFixture.SampleFunction}()")]
    public Task A_runtime_role_cannot_run_a_function_nobody_granted_it(string role, string sql) =>
        DeniedAsync(role, sql);

    // Only the owners create objects: the runtime roles get no CREATE, not even in their own schema.
    [Theory]
    [InlineData(Role.AppCore, $"CREATE TABLE {Schema.Core}.scratch (id integer)")]
    [InlineData(Role.AppCore, $"CREATE TABLE {Schema.Terminology}.scratch (id integer)")]
    [InlineData(Role.AppCore, "CREATE TABLE public.scratch (id integer)")]
    [InlineData(Role.AppCore, "CREATE TEMPORARY TABLE scratch (id integer)")]
    [InlineData(Role.AppAi, $"CREATE TABLE {Schema.Ai}.scratch (id integer)")]
    [InlineData(Role.AppAi, $"CREATE TABLE {Schema.Terminology}.scratch (id integer)")]
    [InlineData(Role.AppAi, "CREATE TABLE public.scratch (id integer)")]
    [InlineData(Role.AppAi, "CREATE TEMPORARY TABLE scratch (id integer)")]
    public Task A_runtime_role_cannot_create_tables(string role, string sql) =>
        DeniedAsync(role, sql);

    [Theory]
    [InlineData(Role.CoreOwner)]
    [InlineData(Role.AppCore)]
    [InlineData(Role.AiOwner)]
    [InlineData(Role.AppAi)]
    [InlineData(Role.TerminologyLoader)]
    public async Task The_bootstrap_stops_when_a_password_is_empty(string role)
    {
        var variable = BootstrapFixture.PasswordVariable(role);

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
        Assert.Contains($"role \"{Role.CoreOwner}\" already exists", rerun.Stderr);
        Assert.Contains("already exists", log);
    }

    private async Task DeniedAsync(string role, string sql)
    {
        var error = await Assert.ThrowsAsync<PostgresException>(() => db.ExecuteAsync(role, sql));

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
    }
}
