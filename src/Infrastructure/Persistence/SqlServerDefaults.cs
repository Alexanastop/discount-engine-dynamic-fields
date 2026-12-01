using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

/// <summary>SQL Server settings shared by every DbContext of the solution, so they can't drift apart.</summary>
public static class SqlServerDefaults
{
    /// <summary>
    /// The SQL Server setup of every context: compatibility level 160, and the migrations history in the
    /// context's own schema, so each context migrates independently. A later setting (a retry policy,
    /// a command timeout) goes here once.
    /// </summary>
    public static void Configure(DbContextOptionsBuilder builder, string connectionString, string schema)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.UseSqlServer(connectionString, sql => sql
            .UseCompatibilityLevel(CompatibilityLevel)
            .MigrationsHistoryTable("__EFMigrationsHistory", schema));
    }

    /// <summary>
    /// SQL Server 2022 (compatibility level 160) is the oldest version this runs on. EF Core only
    /// generates SQL that this version supports.
    /// </summary>
    public const int CompatibilityLevel = 160;

    /// <summary>
    /// The local SQL Server 2022+ default instance, with Windows authentication: used by the EF Core tools
    /// and the integration tests when <c>ConnectionStrings__Default</c> isn't set. TrustServerCertificate
    /// accepts the self-signed certificate of a development machine; never use it against a real server.
    /// </summary>
    public const string LocalConnectionString =
        "Server=localhost;Database=DiscountEngineDynamicFields;Trusted_Connection=True;TrustServerCertificate=True";

    /// <summary>The connection string for the EF Core tools and the tests: the environment variable, or the local one.</summary>
    public static string ConnectionStringFromEnvironment() =>
        Environment.GetEnvironmentVariable("ConnectionStrings__Default") ?? LocalConnectionString;
}
