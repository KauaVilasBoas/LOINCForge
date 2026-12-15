using Xunit;

namespace LoincForge.IntegrationTests.Database;

/// <summary>
/// The exact privileges each role holds after the bootstrap, on every table, sequence and function in
/// the <c>core</c>, <c>ai</c> and <c>terminology</c> schemas, on those schemas and <c>public</c>, and on the
/// database. An allow list: a grant the bootstrap adds by mistake shows up as an extra line, a
/// missing one as a missing line.
/// </summary>
[Collection(BootstrapCollection.Name)]
public sealed class RolePrivilegeListTests
{
    private const string Database = BootstrapFixture.Database;

    // Every privilege of each kind of object (PostgreSQL 18), so none can be granted unnoticed.
    private const string PrivilegesQuery = """
        WITH objects AS (
            SELECT c.oid, c.relkind, c.oid::regclass::text AS name
            FROM pg_class c
            JOIN pg_namespace n ON n.oid = c.relnamespace
            WHERE n.nspname IN ('core', 'ai', 'terminology') AND c.relkind IN ('r', 'S')
        )
        SELECT format('%s %s %s', kind, name, privilege) FROM (
            SELECT 'table' AS kind, o.name, p AS privilege, has_table_privilege(o.oid, p) AS granted
            FROM objects o,
                unnest(ARRAY['SELECT', 'INSERT', 'UPDATE', 'DELETE', 'TRUNCATE', 'REFERENCES', 'TRIGGER', 'MAINTAIN']) p
            WHERE o.relkind = 'r'
            UNION ALL
            SELECT 'sequence', o.name, p, has_sequence_privilege(o.oid, p)
            FROM objects o, unnest(ARRAY['USAGE', 'SELECT', 'UPDATE']) p
            WHERE o.relkind = 'S'
            UNION ALL
            SELECT 'function', f.oid::regprocedure::text, 'EXECUTE', has_function_privilege(f.oid, 'EXECUTE')
            FROM pg_proc f
            JOIN pg_namespace n ON n.oid = f.pronamespace
            WHERE n.nspname IN ('core', 'ai', 'terminology')
            UNION ALL
            SELECT 'schema', s, p, has_schema_privilege(s, p)
            FROM unnest(ARRAY['core', 'ai', 'terminology', 'public']) s, unnest(ARRAY['USAGE', 'CREATE']) p
            UNION ALL
            SELECT 'database', current_database(), p, has_database_privilege(current_database(), p)
            FROM unnest(ARRAY['CONNECT', 'CREATE', 'TEMPORARY']) p
        ) privileges
        WHERE granted
        """;

    private static readonly Dictionary<string, string[]> Expected = new()
    {
        [Role.CoreOwner] = OwnerOf(Schema.Core),
        [Role.AppCore] = RuntimeRoleOf(Schema.Core),
        [Role.AiOwner] = OwnerOf(Schema.Ai),
        [Role.AppAi] = RuntimeRoleOf(Schema.Ai),
        [Role.TerminologyLoader] = OwnerOf(Schema.Terminology),
    };

    private readonly BootstrapFixture db;

    public RolePrivilegeListTests(BootstrapFixture db)
    {
        db.SkipWithoutDocker();
        this.db = db;
    }

    [Theory]
    [InlineData(Role.CoreOwner)]
    [InlineData(Role.AppCore)]
    [InlineData(Role.AiOwner)]
    [InlineData(Role.AppAi)]
    [InlineData(Role.TerminologyLoader)]
    public async Task A_role_holds_exactly_its_listed_privileges(string role)
    {
        var granted = await db.ListAsync(role, PrivilegesQuery);

        var extra = granted.Except(Expected[role]).Order(StringComparer.Ordinal).ToList();
        var missing = Expected[role].Except(granted).Order(StringComparer.Ordinal).ToList();

        // The message names every extra and every missing privilege, untruncated.
        Assert.True(
            extra.Count == 0 && missing.Count == 0,
            $"Extra: [{string.Join(", ", extra)}]{Environment.NewLine}Missing: [{string.Join(", ", missing)}]"
        );
    }

    /// <summary>
    /// An owner holds everything on its own schema and on what it creates there, and nothing on the
    /// other two schemas.
    /// </summary>
    private static string[] OwnerOf(string schema) =>
        [
            $"database {Database} CONNECT",
            "schema public USAGE",
            $"schema {schema} USAGE",
            $"schema {schema} CREATE",
            $"table {schema}.{BootstrapFixture.SampleTable} SELECT",
            $"table {schema}.{BootstrapFixture.SampleTable} INSERT",
            $"table {schema}.{BootstrapFixture.SampleTable} UPDATE",
            $"table {schema}.{BootstrapFixture.SampleTable} DELETE",
            $"table {schema}.{BootstrapFixture.SampleTable} TRUNCATE",
            $"table {schema}.{BootstrapFixture.SampleTable} REFERENCES",
            $"table {schema}.{BootstrapFixture.SampleTable} TRIGGER",
            $"table {schema}.{BootstrapFixture.SampleTable} MAINTAIN",
            $"sequence {schema}.{BootstrapFixture.SampleSequence} USAGE",
            $"sequence {schema}.{BootstrapFixture.SampleSequence} SELECT",
            $"sequence {schema}.{BootstrapFixture.SampleSequence} UPDATE",
            $"function {schema}.{BootstrapFixture.SampleFunction}() EXECUTE",
        ];

    /// <summary>
    /// A runtime role: DML (no TRUNCATE, which ignores RLS) and the sequences of its own service's
    /// schema, read-only on terminology, no CREATE anywhere and no function nobody granted it.
    /// </summary>
    private static string[] RuntimeRoleOf(string schema) =>
        [
            $"database {Database} CONNECT",
            "schema public USAGE",
            $"schema {schema} USAGE",
            $"schema {Schema.Terminology} USAGE",
            $"table {schema}.{BootstrapFixture.SampleTable} SELECT",
            $"table {schema}.{BootstrapFixture.SampleTable} INSERT",
            $"table {schema}.{BootstrapFixture.SampleTable} UPDATE",
            $"table {schema}.{BootstrapFixture.SampleTable} DELETE",
            $"sequence {schema}.{BootstrapFixture.SampleSequence} USAGE",
            $"table {Schema.Terminology}.{BootstrapFixture.SampleTable} SELECT",
        ];
}
