namespace LoincForge.AppHost;

/// <summary>
/// What <c>deploy/postgres/init</c> expects from its container: the image, the database, the roles it
/// creates and the variable that carries each role's password. Linked into the integration tests,
/// so they always run the same image and the same names as the AppHost.
/// </summary>
internal static class DatabaseBootstrap
{
    public const string ImageName = "pgvector/pgvector";

    public const string ImageTag = "1.0.0-pg18";

    public const string Image = $"{ImageName}:{ImageTag}";

    /// <summary>The one database; the init script runs in it.</summary>
    public const string Database = "loincforge";

    /// <summary>Every role the init script creates (<c>deploy/postgres/README.md</c>).</summary>
    public static readonly string[] Roles =
    [
        DatabaseRole.CoreOwner,
        DatabaseRole.AppCore,
        DatabaseRole.AiOwner,
        DatabaseRole.AppAi,
        DatabaseRole.TerminologyLoader,
    ];

    /// <summary>The environment variable the init script reads a role's password from.</summary>
    public static string PasswordVariable(string role) => $"{role.ToUpperInvariant()}_PASSWORD";
}

/// <summary>The roles <c>deploy/postgres/init</c> creates, one per writer (ADR 001).</summary>
internal static class DatabaseRole
{
    public const string CoreOwner = "core_owner";
    public const string AppCore = "app_core";
    public const string AiOwner = "ai_owner";
    public const string AppAi = "app_ai";
    public const string TerminologyLoader = "terminology_loader";
}
