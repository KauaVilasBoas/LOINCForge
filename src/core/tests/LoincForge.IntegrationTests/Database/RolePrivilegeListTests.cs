using LoincForge.AppHost;
using Xunit;

namespace LoincForge.IntegrationTests.Database;

/// <summary>
/// What each role is after the bootstrap, as allow lists: its attributes, its memberships, its settings,
/// and every privilege it holds on the database, on every schema that is not PostgreSQL's own, and on
/// every table, view, sequence and function in them that no extension owns. Anything the bootstrap
/// grants by mistake shows up as an extra line, anything it forgets as a missing one.
/// </summary>
[Collection(BootstrapCollection.Name)]
public sealed class RolePrivilegeListTests
{
    private const string Database = DatabaseBootstrap.Database;

    // Every privilege of each kind of object (PostgreSQL 18), so none can be granted unnoticed. Schemas
    // and objects are read from the catalogs, so a new one shows up too; pgvector's own objects in
    // public are left out.
    private const string PrivilegesQuery = """
        WITH schemas AS (
            SELECT oid, nspname FROM pg_namespace
            WHERE nspname !~ '^pg_' AND nspname <> 'information_schema'
        ),
        relations AS (
            SELECT c.oid, c.relkind, c.oid::regclass::text AS name
            FROM pg_class c
            JOIN schemas s ON s.oid = c.relnamespace
            WHERE c.relkind IN ('r', 'p', 'v', 'm', 'f', 'S')
                AND NOT EXISTS (
                    SELECT 1 FROM pg_depend d
                    WHERE d.classid = 'pg_class'::regclass AND d.objid = c.oid AND d.deptype = 'e'
                )
        ),
        functions AS (
            SELECT f.oid, f.oid::regprocedure::text AS name
            FROM pg_proc f
            JOIN schemas s ON s.oid = f.pronamespace
            WHERE NOT EXISTS (
                SELECT 1 FROM pg_depend d
                WHERE d.classid = 'pg_proc'::regclass AND d.objid = f.oid AND d.deptype = 'e'
            )
        )
        SELECT format('%s %s %s', kind, name, privilege) FROM (
            SELECT 'table', r.name, p, has_table_privilege(r.oid, p)
            FROM relations r,
                unnest(ARRAY['SELECT', 'INSERT', 'UPDATE', 'DELETE', 'TRUNCATE', 'REFERENCES', 'TRIGGER', 'MAINTAIN']) p
            WHERE r.relkind <> 'S'
            UNION ALL
            SELECT 'sequence', r.name, p, has_sequence_privilege(r.oid, p)
            FROM relations r, unnest(ARRAY['USAGE', 'SELECT', 'UPDATE']) p
            WHERE r.relkind = 'S'
            UNION ALL
            SELECT 'function', f.name, 'EXECUTE', has_function_privilege(f.oid, 'EXECUTE')
            FROM functions f
            UNION ALL
            SELECT 'schema', s.nspname, p, has_schema_privilege(s.oid, p)
            FROM schemas s, unnest(ARRAY['USAGE', 'CREATE']) p
            UNION ALL
            SELECT 'database', current_database(), p, has_database_privilege(current_database(), p)
            FROM unnest(ARRAY['CONNECT', 'CREATE', 'TEMPORARY']) p
        ) privileges (kind, name, privilege, granted)
        WHERE granted
        """;

    /// <summary>Every attribute of a role, as one line.</summary>
    private const string AttributesQuery = """
        SELECT format(
            'super=%s inherit=%s createrole=%s createdb=%s login=%s replication=%s bypassrls=%s connlimit=%s validuntil=%s',
            rolsuper, rolinherit, rolcreaterole, rolcreatedb, rolcanlogin, rolreplication, rolbypassrls,
            rolconnlimit, coalesce(rolvaliduntil::text, 'none'))
        FROM pg_roles WHERE rolname = current_user
        """;

    /// <summary>Each bootstrap role: can log in and nothing else, no limit, no expiry.</summary>
    private const string BootstrapRoleAttributes =
        "super=f inherit=t createrole=f createdb=f login=t replication=f bypassrls=f connlimit=-1 validuntil=none";

    private static readonly string RoleArray =
        $"ARRAY[{string.Join(", ", DatabaseBootstrap.Roles.Select(role => $"'{role}'"))}]";

    private static readonly Dictionary<string, string[]> Expected = new()
    {
        [DatabaseRole.CoreOwner] = OwnerOf(Schema.Core),
        [DatabaseRole.AppCore] = RuntimeRoleOf(Schema.Core),
        [DatabaseRole.AiOwner] = OwnerOf(Schema.Ai),
        [DatabaseRole.AppAi] = RuntimeRoleOf(Schema.Ai),
        [DatabaseRole.TerminologyLoader] = OwnerOf(Schema.Terminology),
    };

    private readonly BootstrapFixture db;

    public RolePrivilegeListTests(BootstrapFixture db)
    {
        db.SkipWithoutDocker();
        this.db = db;
    }

    public static TheoryData<string> AllRoles => new(DatabaseBootstrap.Roles);

    [Theory]
    [MemberData(nameof(AllRoles))]
    public async Task A_role_holds_exactly_its_listed_privileges(string role)
    {
        var granted = await db.ListAsync(role, PrivilegesQuery);

        AssertSameLines(Expected[role], granted);
    }

    [Theory]
    [MemberData(nameof(AllRoles))]
    public async Task A_role_has_exactly_the_listed_attributes(string role)
    {
        var attributes = await db.ListAsync(role, AttributesQuery);

        AssertSameLines([BootstrapRoleAttributes], attributes);
    }

    // A role that belongs to another inherits or can SET ROLE to its privileges, which the lists
    // above would not show.
    [Fact]
    public async Task No_bootstrap_role_belongs_to_a_role_or_has_members()
    {
        var memberships = await db.ListAsync(
            DatabaseRole.AppCore,
            $"""
            SELECT format('%s member of %s', member::regrole, roleid::regrole) FROM pg_auth_members
            WHERE member::regrole::text = ANY({RoleArray}) OR roleid::regrole::text = ANY({RoleArray})
            """
        );

        AssertSameLines([], memberships);
    }

    [Fact]
    public async Task The_only_roles_besides_PostgreSQLs_own_are_the_superuser_and_the_bootstrap_roles()
    {
        var roles = await db.ListAsync(
            DatabaseRole.AppCore,
            "SELECT rolname::text FROM pg_roles WHERE rolname !~ '^pg_'"
        );

        AssertSameLines(["postgres", .. DatabaseBootstrap.Roles], roles);
    }

    // A setting on a database or a role (ALTER DATABASE/ROLE ... SET, ALTER ROLE ALL included)
    // applies to every session, so one on app.tenant_id would give a connection a tenant before any
    // transaction sets it. None is expected anywhere.
    [Fact]
    public async Task No_database_or_role_has_settings()
    {
        var settings = await db.ListAsync(
            DatabaseRole.AppCore,
            """
            SELECT format('%s %s %s', coalesce(r.rolname, '*'), coalesce(d.datname, '*'), s.setconfig)
            FROM pg_db_role_setting s
            LEFT JOIN pg_roles r ON r.oid = s.setrole
            LEFT JOIN pg_database d ON d.oid = s.setdatabase
            """
        );

        AssertSameLines([], settings);
    }

    // Whatever sets it (a role or database setting, ALTER SYSTEM, a server option), a new runtime
    // connection must start with no tenant: ADR 003 sets it per transaction from the token.
    [Theory]
    [InlineData(DatabaseRole.AppCore)]
    [InlineData(DatabaseRole.AppAi)]
    public async Task A_new_runtime_connection_has_no_tenant(string role)
    {
        var tenant = await db.ListAsync(
            role,
            "SELECT coalesce(current_setting('app.tenant_id', true), '')"
        );

        AssertSameLines([""], tenant);
    }

    /// <summary>The message names every extra and every missing line, untruncated.</summary>
    private static void AssertSameLines(IEnumerable<string> expected, IEnumerable<string> actual)
    {
        var extra = actual.Except(expected).Order(StringComparer.Ordinal).ToList();
        var missing = expected.Except(actual).Order(StringComparer.Ordinal).ToList();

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
