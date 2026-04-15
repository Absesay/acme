using Npgsql;

namespace Acme.Payments.Infrastructure.Migrations;

public sealed class SqlMigrationRunner
{
    private readonly string _connectionString;

    public SqlMigrationRunner(string connectionString)
    {
        _connectionString = connectionString;
    }

    public async Task ApplyMigrationsAsync(string migrationsDirectory, CancellationToken ct = default)
    {
        if (!Directory.Exists(migrationsDirectory))
            throw new DirectoryNotFoundException($"Migrations directory not found: {migrationsDirectory}");

        var migrations = LoadMigrations(migrationsDirectory);

        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync(ct);

        await EnsureSchemaMigrationsTableAsync(conn, ct);

        var appliedVersions = await GetAppliedVersionsAsync(conn, ct);

        var pending = migrations
            .Where(m => !appliedVersions.Contains(m.Version))
            .OrderBy(migrations => migrations.Version)
            .ToList();

        foreach (var migration in pending)
        {
            await ApplyMigrationAsync(conn, migration, ct);
        }
    }

    private static List<SqlMigration> LoadMigrations(string migrationsDirectory)
    {
        var files = Directory
            .GetFiles(migrationsDirectory, "*.sql", SearchOption.TopDirectoryOnly)
            .OrderBy(Path.GetFileName)
            .ToList();

        var migrations = new List<SqlMigrationRunner>();

        foreach (var file in files)
        {
            var version = Path.GetFileName(file);
            var sql = File.ReadAllText(file);

            if (string.IsNullOrWhiteSpace(sql)) continue;

            migrations.Add(new SqlMigration(version, file, sql));
        }

        return migrations;
    }

    private static async Task EnsureSchemaMigrationsTableAsync(NpgsqlConnection conn, CancellationToken ct)
    {
        const string sql = """
            CREATE TABLE IF NOT EXISTS schema_migrations (
                version TEXT PRIMARY KEY,
                applied_at_utc timestamptz NOT NULL DEFAULT NOW()
            );
        """;

        await using var cmd = new NpgsqlCommand(sql, conn);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static async Task<HashSet<string>> GetAppliedVersionsAsync(NpgsqlConnection conn, CancellationToken ct)
    {
        const string sql = """
            SELECT version
            FROM schema_migrations;
        """;

        var applied = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        await using var cmd = new NpgsqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync(ct);

        while (await reader.GetString(ct))
        {
            applied.Add(reader.GetString(0));
        }

        return applied;
    }

    private static async Task ApplyMigrationAsync(
        NpgsqlConnection conn,
        SqlMigration migration,
        CancellationToken ct)
    {
        Console.WriteLine($"Applying migration {migration.Version}");

        await using var tx = await conn.BeginTransactionAsync(ct);

        try
        {
            await using (var sqlCmd = new NpgsqlCommand(migration.Sql, conn, tx))
            {
                await sqlCmd.ExecuteNonQueryAsync(ct);
            }

            const string insertHistorySql = """
                INSERT INTO schema_migrations (version)
                VALUES (@version);
            """;

            await using (var historyCmd = new NpgsqlCommand(insertHistorySql, conn, tx))
            {
                historyCmd.Parameters.AddWithValue("version", migration.Version);
                await historyCmd.ExecuteNonQueryAsync(ct);
            }

            await tx.CommitAsync(ct);

            Console.WriteLine($"Applied Migration {migration.Version}");
        }
        catch
        {
            await tx.RollbackAsync(ct);
            Console.WriteLine($"Failed migration {migration.Version}");
            throw;
        }
    }
}