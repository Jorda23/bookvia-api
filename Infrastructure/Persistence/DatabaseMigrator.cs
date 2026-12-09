using Npgsql;

namespace Bookvia.Api.Infrastructure.Persistence;

internal static class DatabaseMigrator
{
    public static async Task ApplyPendingAsync(
        NpgsqlDataSource database,
        CancellationToken cancellationToken = default)
    {
        var migrationsDirectory = Path.Combine(AppContext.BaseDirectory, "Migrations");
        var migrationFiles = Directory.GetFiles(migrationsDirectory, "*.sql")
            .Order(StringComparer.Ordinal)
            .ToArray();

        await using var connection = await database.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        await using (var createHistoryCommand = new NpgsqlCommand(
            """
            CREATE TABLE IF NOT EXISTS bookvia_schema_migrations (
                version text PRIMARY KEY,
                applied_at timestamptz NOT NULL DEFAULT now()
            );
            """,
            connection,
            transaction))
        {
            await createHistoryCommand.ExecuteNonQueryAsync(cancellationToken);
        }

        await using (var lockCommand = new NpgsqlCommand(
            "SELECT pg_advisory_xact_lock(742191031);",
            connection,
            transaction))
        {
            await lockCommand.ExecuteNonQueryAsync(cancellationToken);
        }

        foreach (var migrationFile in migrationFiles)
        {
            var version = Path.GetFileNameWithoutExtension(migrationFile);
            await using var checkCommand = new NpgsqlCommand(
                "SELECT EXISTS (SELECT 1 FROM bookvia_schema_migrations WHERE version = @version);",
                connection,
                transaction);
            checkCommand.Parameters.AddWithValue("version", version);
            var alreadyApplied = (bool)(await checkCommand.ExecuteScalarAsync(cancellationToken)
                ?? false);

            if (alreadyApplied)
            {
                continue;
            }

            var sql = await File.ReadAllTextAsync(migrationFile, cancellationToken);
            await using var migrationCommand = new NpgsqlCommand(sql, connection, transaction);
            await migrationCommand.ExecuteNonQueryAsync(cancellationToken);

            await using var appliedCommand = new NpgsqlCommand(
                "INSERT INTO bookvia_schema_migrations (version) VALUES (@version);",
                connection,
                transaction);
            appliedCommand.Parameters.AddWithValue("version", version);
            await appliedCommand.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }
}
