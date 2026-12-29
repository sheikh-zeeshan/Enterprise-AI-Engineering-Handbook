using Microsoft.Data.SqlClient;

namespace SeedGenerator;

internal sealed record DatabaseTable(string Name, string OrderBy);

internal sealed class SeedDatabase(ProjectPaths paths)
{
    public async Task<int> ApplyAsync(string sql)
    {
        await using var connection = await OpenAsync();
        await using var insert = new SqlCommand(sql, connection) { CommandTimeout = 90 };
        return (int)(await insert.ExecuteScalarAsync() ?? throw new InvalidOperationException("Missing insert count."));
    }

    private async Task<SqlConnection> OpenAsync()
    {
        var file = paths.DatabaseFile;
        if (!File.Exists(file)) throw new FileNotFoundException("Missing development database: " + file);
        var connectionString = Environment.GetEnvironmentVariable("ALPHA_SQL_CONNECTION") ??
            new SqlConnectionStringBuilder
            {
                DataSource = @"(localdb)\MSSQLLocalDB",
                AttachDBFilename = file,
                IntegratedSecurity = true,
                TrustServerCertificate = true,
                ConnectTimeout = 10
            }.ConnectionString;
        var connection = new SqlConnection(connectionString);
        try
        {
            await connection.OpenAsync();
            await using var check = new SqlCommand("SELECT physical_name FROM sys.database_files WHERE file_id = 1", connection);
            if (!string.Equals(await check.ExecuteScalarAsync() as string, file, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Connected database does not match the development MDF.");
            return connection;
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    public async Task<IReadOnlyList<DatabaseTable>> GetTablesAsync()
    {
        await using var connection = await OpenAsync();
        const string catalog = """
            SELECT QUOTENAME(s.name) + '.' + QUOTENAME(t.name),
                   QUOTENAME(c.name)
            FROM sys.tables t
            JOIN sys.schemas s ON s.schema_id=t.schema_id
            JOIN sys.indexes i ON i.object_id=t.object_id AND i.is_primary_key=1
            JOIN sys.index_columns k ON k.object_id=i.object_id AND k.index_id=i.index_id
            JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id
            WHERE s.name IN ('customer','catalog','station','booking') OR (s.name='dbo' AND t.name='AlphaSchemaMigration')
            ORDER BY s.name,t.name,k.key_ordinal
            """;
        var keys = new Dictionary<string, string>();
        await using (var tables = new SqlCommand(catalog, connection))
        await using (var reader = await tables.ExecuteReaderAsync())
            while (await reader.ReadAsync())
            {
                var table = reader.GetString(0);
                var column = reader.GetString(1);
                keys[table] = keys.TryGetValue(table, out var prior) ? prior + "," + column : column;
            }
        if (keys.Count == 0) throw new InvalidOperationException("Apply migration 001 before browsing.");
        return keys.Select(pair => new DatabaseTable(pair.Key, pair.Value)).ToArray();
    }

    public async Task<long> CountAsync(DatabaseTable table)
    {
        await using var connection = await OpenAsync();
        await using var count = new SqlCommand($"SELECT COUNT_BIG(*) FROM {table.Name}", connection);
        return Convert.ToInt64(await count.ExecuteScalarAsync());
    }

    public async Task<List<Dictionary<string, object>>> ReadPageAsync(DatabaseTable table, long offset, int size)
    {
        // Both identifiers come from the quoted SQL Server catalog results.
        await using var connection = await OpenAsync();
        await using var page = new SqlCommand(
            $"SELECT * FROM {table.Name} ORDER BY {table.OrderBy} OFFSET @offset ROWS FETCH NEXT @size ROWS ONLY", connection);
        page.Parameters.Add("@offset", System.Data.SqlDbType.BigInt).Value = offset;
        page.Parameters.Add("@size", System.Data.SqlDbType.Int).Value = size;
        await using var reader = await page.ExecuteReaderAsync();
        var rows = new List<Dictionary<string, object>>();
        while (await reader.ReadAsync())
        {
            var row = new Dictionary<string, object>();
            for (int i = 0; i < reader.FieldCount; i++)
                row.Add(reader.GetName(i), reader.GetValue(i));
            rows.Add(row);
        }
        return rows;
    }
}
