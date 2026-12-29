using System.Text;

namespace SeedGenerator;

internal sealed class SeedScript(ProjectPaths paths)
{
    private static string Literal(string value) => "N'" + value.Replace("'", "''") + "'";

    public string Build(Fixtures fixtures)
    {
        var sql = new StringBuilder($"""
            -- Alpha retail reference fixtures. Run in the database containing this MDF.
            SET NOCOUNT ON;
            SET XACT_ABORT ON;
            IF DB_ID() <= 4 OR NOT EXISTS (SELECT 1 FROM sys.database_files
                WHERE file_id = 1 AND physical_name = {Literal(paths.DatabaseFile)})
                THROW 51200, 'Wrong database file. Select the configured Alpha development database.', 1;
            IF NOT EXISTS (SELECT 1 FROM dbo.AlphaSchemaMigration WHERE Revision = 1)
                THROW 51201, 'Apply migration 001 first.', 1;
            BEGIN TRY
                BEGIN TRANSACTION;
                DECLARE @lock int, @inserted int = 0;
                EXEC @lock = sys.sp_getapplock @Resource = 'Alpha.SeedGenerator',
                    @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 15000;
                IF @lock < 0 THROW 51202, 'Could not lock fixtures.', 1;

            """);
        var step = 0;
        foreach (var group in fixtures.InsertionOrder)
        {
            sql.AppendLine($"    -- {++step}. {group.Key} ({group.Count()} planned rows)");
            foreach (var row in group)
                AppendInsert(sql, row);
        }

        sql.AppendLine("""
                COMMIT;
                SELECT @inserted AS InsertedRows;
            END TRY
            BEGIN CATCH
                IF XACT_STATE() <> 0 ROLLBACK;
                THROW;
            END CATCH;
            """);
        return sql.ToString();
    }

    private static void AppendInsert(StringBuilder sql, FixtureRow row)
    {
        var (table, columns, values) = row;
        var fields = string.Join(", ", columns.Select(c => $"[{c}]"));
        var literals = string.Join(", ", values.Select(Literal));
        // Compare complete fixture values. A conflicting key aborts the batch instead of overwriting edits.
        var predicate = string.Join(" AND ", columns.Zip(values, (c, v) => $"[{c}] = {Literal(v)}"));
        if (table is not ("catalog.ServiceVehicleType" or "station.StationVehicleType" or
            "station.TechnicianQualification" or "station.OpeningHours" or "station.BayStaffingBlock"))
            predicate += " AND IsActive = 1";
        if (columns.Contains("ValidFrom")) predicate += " AND ValidTo IS NULL";
        sql.AppendLine($"""
                IF NOT EXISTS (SELECT 1 FROM {table} WITH (UPDLOCK, HOLDLOCK) WHERE {predicate})
                BEGIN
                    INSERT INTO {table} ({fields}) VALUES ({literals});
                    SET @inserted += 1;
                END;
            """);
    }

    public async Task<string> ExportAsync(Fixtures fixtures, DateOnly date, string? output)
    {
        var path = output ?? Path.Combine(paths.Root, "database", "seed", $"retail-{date:yyyyMMdd}-{Guid.NewGuid():N}.sql");
        if (!path.EndsWith(".sql", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Choose a .sql filename.");

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
        await using var writer = new StreamWriter(stream, new UTF8Encoding(true));
        await writer.WriteAsync(Build(fixtures));
        return path;
    }
}
