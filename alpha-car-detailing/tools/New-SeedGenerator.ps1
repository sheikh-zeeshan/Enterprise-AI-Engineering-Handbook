# Run from any directory with Windows PowerShell 5.1 or PowerShell 7.
# .\New-SeedGenerator.ps1
[CmdletBinding()]
param([string]$PackageSource)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$target = Join-Path $PSScriptRoot 'SeedGenerator'
$oldName = 'AlphaCarDetailing.SeedGenerator'
$legacy = Join-Path $PSScriptRoot $oldName
$solution = Join-Path $root 'AlphaCarDetailing.slnx'
$baseline = Join-Path $root 'AlphaBaseline.cmd'
$packages = Join-Path $root 'Directory.Packages.props'
$encoding = [Text.UTF8Encoding]::new($false)

if (Test-Path -LiteralPath $target) {
    throw "SeedGenerator already exists. Existing files are protected. Run: dotnet run --project ""$target"""
}
foreach ($file in @($solution,$baseline,$packages,(Join-Path $root 'global.json'),(Join-Path $root 'Directory.Build.props'))) {
    if (!(Test-Path -LiteralPath $file -PathType Leaf)) { throw "Missing $file" }
}
$original = @{}
$updated = @{}
foreach ($file in @($solution,$baseline,$packages)) {
    $original[$file] = [IO.File]::ReadAllBytes($file)
    $updated[$file] = [IO.File]::ReadAllText($file).Replace($oldName,'SeedGenerator')
}
$solutionXml = [xml]$updated[$solution]
$projectPath = 'tools/SeedGenerator/SeedGenerator.csproj'
if (!$solutionXml.SelectSingleNode("//Project[@Path='$projectPath']")) {
    $toolsFolder = $solutionXml.SelectSingleNode("/Solution/Folder[@Name='/tools/']")
    if (!$toolsFolder) {
        $toolsFolder = $solutionXml.CreateElement('Folder')
        $toolsFolder.SetAttribute('Name','/tools/')
        [void]$solutionXml.DocumentElement.AppendChild($toolsFolder)
    }
    $newProject = $solutionXml.CreateElement('Project')
    $newProject.SetAttribute('Path',$projectPath)
    [void]$toolsFolder.AppendChild($newProject)
    $updated[$solution] = $solutionXml.OuterXml
}
$versions = [ordered]@{
    'Microsoft.Extensions.DependencyInjection' = '10.0.0'
    'Microsoft.Data.SqlClient' = '6.1.6'
    # Override the transitive 9.0.11 dependency in both staged and installed builds.
    'System.Security.Cryptography.Pkcs' = '10.0.13'
    'Serilog' = '4.3.1'
    'Serilog.Sinks.File' = '7.0.0'
}
foreach ($entry in $versions.GetEnumerator()) {
    if (!$updated[$packages].Contains('Include="' + $entry.Key + '"')) {
        $line = '    <PackageVersion Include="' + $entry.Key + '" Version="' + $entry.Value + '" />'
        $updated[$packages] = $updated[$packages].Replace('  </ItemGroup>', $line + [Environment]::NewLine + '  </ItemGroup>')
    }
}
$sources = [ordered]@{
    'Application.cs' = @'
using System.Globalization;
using Serilog;
using Spectre.Console;

namespace SeedGenerator;

internal sealed class Application(DataGenerator generator, SeedScript script, SeedDatabase database,
    DatabaseBrowser browser, ProjectPaths paths, ILogger logger)
{
    public async Task<int> RunAsync(string[] args)
    {
        try
        {
            string command = args.FirstOrDefault()?.ToLowerInvariant() ?? "menu";
            if (command is "help" or "--help")
            {
                Console.WriteLine("SeedGenerator [menu|preview|apply|export-sql|browse] [--count 2] [--start 1] [--date yyyy-MM-dd] [--seed 101] [--output file.sql]");
                Console.WriteLine("--count selects customer/vehicle pairs. --start sets the first customer number. Matching rows are skipped.");
                Console.WriteLine("Use ALPHA_SQL_CONNECTION for an attached database. Default: LocalDB. Apply checks the exact MDF path.");
                return 0;
            }
            if (command == "menu" && Console.IsInputRedirected) command = "preview";
            var date = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(5)).AddDays(1);
            var seed = int.Parse(Environment.GetEnvironmentVariable("ALPHA_SEED") ?? "101");
            int count = 2;
            int startNumber = 1;
            string? output = null;
            for (int i = 1; i < args.Length; i += 2)
            {
                if (i + 1 >= args.Length) throw new ArgumentException("Missing option value.");
                switch (args[i])
                {
                    case "--count": count = int.Parse(args[i + 1]); break;
                    case "--start": startNumber = int.Parse(args[i + 1]); break;
                    case "--date": date = DateOnly.ParseExact(args[i + 1], "yyyy-MM-dd", CultureInfo.InvariantCulture); break;
                    case "--seed": seed = int.Parse(args[i + 1]); break;
                    case "--output": output = Path.GetFullPath(args[i + 1]); break;
                    default: throw new ArgumentException("Unknown option. Use --help.");
                }
            }
            if (date.Year < 2020) throw new ArgumentException("Choose a service date from 2020 onward.");

            do
            {
                Console.WriteLine($"Alpha Central | {date:yyyy-MM-dd} 08:00-09:00 UTC | Seed {seed} | PKR 800 / 30 minutes");
                var action = command == "menu"
                    ? AnsiConsole.Prompt(new SelectionPrompt<string>().Title("SeedGenerator").AddChoices("preview", "export-sql", "apply", "browse", "exit"))
                    : command;
                if (action == "exit") return 0;
                if (action == "browse")
                {
                    logger.Information("Browsing reference data");
                    Console.WriteLine(paths.DatabaseFile);
                    await browser.BrowseAsync();
                    continue;
                }
                if (command == "menu")
                {
                    count = AskPositive("Customer and vehicle pairs", count);
                    startNumber = AskPositive("First customer number", startNumber);
                }
                var plan = generator.Generate(date, seed, count, startNumber);
                logger.Information("{Action} for {ServiceDate} with seed {Seed}, count {Count}, start {Start}",
                    action, date, seed, count, startNumber);
                ShowOrder(plan, startNumber, count);
                switch (action)
                {
                    case "preview":
                        Preview(plan);
                        break;
                    case "export-sql":
                        var path = await script.ExportAsync(plan, date, output);
                        Console.WriteLine($"SQL exported to {path}");
                        logger.Information("Exported {Path}", path);
                        break;
                    case "apply":
                        Console.WriteLine(paths.DatabaseFile);
                        if (command == "menu" && !AnsiConsole.Confirm("Apply the reference fixtures?", false)) break;
                        var inserted = await database.ApplyAsync(script.Build(plan));
                        Console.WriteLine($"Committed {inserted} new rows out of {plan.Rows.Count} fixtures.");
                        logger.Information("Committed {Inserted} reference rows", inserted);
                        break;
                    default: throw new ArgumentException("Unknown command. Use --help.");
                }
            } while (command == "menu");
            return 0;
        }
        catch (Exception ex)
        {
            logger.Error("SeedGenerator failed: {Type} ({Code})", ex.GetType().Name, ex.HResult);
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
    }

    private static int AskPositive(string label, int defaultValue) =>
        AnsiConsole.Prompt(new TextPrompt<int>(label)
            .DefaultValue(defaultValue)
            .Validate(value => value > 0 ? ValidationResult.Success() : ValidationResult.Error("Enter a positive number.")));

    private static void ShowOrder(Fixtures plan, int start, int count)
    {
        Console.WriteLine($"Customers {start} through {start + (count - 1)}. Existing matching rows are skipped.");
        var counts = new Table().AddColumns("Order", "Reference table", "Planned rows");
        int step = 0;
        foreach (var group in plan.InsertionOrder)
            counts.AddRow((++step).ToString(), group.Key, group.Count().ToString());
        AnsiConsole.Write(counts);
        Console.WriteLine($"{plan.Rows.Count} reference rows planned. No existing rows are deleted or updated.");
    }

    private static void Preview(Fixtures plan)
    {
        foreach (var group in plan.InsertionOrder)
        {
            foreach (var row in group.Where(r => r.Columns[0] == "Id").Take(5))
                Console.WriteLine($"{row.Table}: {string.Join(" | ", row.Values)}");
        }
    }
}
'@
    'DatabaseBrowser.cs' = @'
using Spectre.Console;

namespace SeedGenerator;

internal sealed class DatabaseBrowser(SeedDatabase database)
{
    private const int PageSize = 10;

    public async Task BrowseAsync()
    {
        var tables = (await database.GetTablesAsync()).ToDictionary(t => t.Name);
        while (true)
        {
            var name = AnsiConsole.Prompt(new SelectionPrompt<string>().Title("Table").PageSize(12)
                .UseConverter(Markup.Escape).AddChoices(tables.Keys.Append("Back")));
            if (name == "Back") return;

            var selected = tables[name];
            var total = await database.CountAsync(selected);
            long offset = 0;
            while (true)
            {
                Console.WriteLine($"{name} | {total} rows | Page {offset / PageSize + 1}");
                foreach (var row in await database.ReadPageAsync(selected, offset, PageSize))
                {
                    var table = new Table().AddColumns("Column", "Value");
                    foreach (var (column, item) in row)
                    {
                        var value = item switch
                        {
                            DBNull => "NULL",
                            byte[] bytes => Convert.ToHexString(bytes),
                            DateTime time => time.ToString("yyyy-MM-dd HH:mm:ss.fff"),
                            _ => item.ToString() ?? ""
                        };
                        table.AddRow(Markup.Escape(column), Markup.Escape(value));
                    }
                    AnsiConsole.Write(table);
                }

                var actions = new List<string>();
                if (offset + PageSize < total) actions.Add("Next");
                if (offset > 0) actions.Add("Previous");
                actions.Add("Tables");
                var choice = AnsiConsole.Prompt(new SelectionPrompt<string>().AddChoices(actions));
                if (choice == "Tables") break;
                offset += choice == "Next" ? PageSize : -PageSize;
            }
        }
    }
}
'@
    'DataGenerator.cs' = @'
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Bogus;

namespace SeedGenerator;

internal sealed class DataGenerator
{
    private static string Id(string key)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes("alpha/retail/v1/" + key));
        return new Guid(hash.AsSpan(0, 16)).ToString();
    }

    public Fixtures Generate(DateOnly date, int seed, int count = 2, int startNumber = 1)
    {
        if (count < 1 || startNumber < 1 || (long)startNumber + count - 1 > int.MaxValue)
            throw new ArgumentException("Use positive customer numbers and a range within Int32.");

        var fixtures = new Fixtures();
        var faker = new Faker("en") { Random = new Randomizer(seed) };
        // Preserve the original two customer names and five technicians for existing databases.
        var initialNames = new[] { faker.Name.FullName(), faker.Name.FullName() };
        var car = Id("car");
        var service = Id("wash");
        var version = Id("wash/v1");
        var station = Id("central");
        const string since = "20200101";
        fixtures.Add("catalog.VehicleType", "Id Code", car, "CAR");
        for (int offset = 0; offset < count; offset++)
        {
            int i = startNumber + offset;
            var name = i <= initialNames.Length
                ? initialNames[i - 1]
                : new Faker("en") { Random = new Randomizer(unchecked(seed + i)) }.Name.FullName();
            var registration = i switch
            {
                1 => "LEA-1234",
                2 => "LEA-5678",
                _ => $"ALPHA-{i:000000}"
            };
            var person = Id($"person/{i}");
            var account = Id($"account/{i}");
            var vehicle = Id($"vehicle/{i}");
            fixtures.Add("customer.Person", "Id FullName LocalActorKey", person, name, $"dev-customer-{i:00}");
            fixtures.Add("customer.CustomerAccount", "Id AccountNumber PrimaryPersonId DisplayName BillingCurrency",
                account, $"CUSTOMER-{i:00}", person, name, "PKR");
            fixtures.Add("customer.Vehicle", "Id RegistrationNumber RegistrationJurisdiction VehicleTypeId",
                vehicle, registration, "PK-PB", car);
            fixtures.Add("customer.AccountVehicle", "Id CustomerAccountId VehicleId ValidFrom",
                Id($"link/{i}"), account, vehicle, since);
        }
        fixtures.Add("catalog.Service", "Id ServiceCode Name", service, "SERVICE-01", "Exterior wash");
        fixtures.Add("catalog.ServiceVersion", "Id ServiceId VersionNumber DurationMinutes RequiredBayType QualificationCode ValidFrom",
            version, service, "1", "30", "Standard", "WASH", since);
        fixtures.Add("catalog.ServiceVehicleType", "ServiceVersionId VehicleTypeId", version, car);
        fixtures.Add("catalog.PriceVersion", "Id ServiceVersionId VehicleTypeId Currency UnitPrice TaxRate ValidFrom",
            Id("rate"), version, car, "PKR", "800.0000", "0.000000", since);
        fixtures.Add("station.Station", "Id StationCode Name TimeZoneId", station, "STATION-01", "Alpha Central", "Pakistan Standard Time");
        fixtures.Add("station.StationService", "StationId ServiceId ValidFrom", station, service, since);
        fixtures.Add("station.StationVehicleType", "StationId VehicleTypeId", station, car);
        for (int day = 1; day <= 7; day++)
            fixtures.Add("station.OpeningHours", "StationId IsoWeekday LocalOpen LocalClose ValidFrom",
                station, day.ToString(CultureInfo.InvariantCulture), "09:00:00", "18:00:00", since);

        for (int i = 1; i <= 5; i++)
        {
            var bay = Id($"bay/{i}");
            var staff = Id($"staff/{i}");
            fixtures.Add("station.Bay", "Id StationId BayCode BayType", bay, station, $"BAY-{i:00}", i == 5 ? "Detailing" : "Standard");
            fixtures.Add("station.Technician", "Id StaffCode DisplayName", staff, $"STAFF-{i:00}", faker.Name.FullName());
            fixtures.Add("station.TechnicianQualification", "TechnicianId QualificationCode", staff, "WASH");
            for (int minute = 0; minute < 60; minute += 15)
            {
                var start = date.ToDateTime(new TimeOnly(8, minute));
                fixtures.Add("station.BayStaffingBlock", "BayId SlotStartUtc TechnicianId QualificationCode",
                    bay, start.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture), staff, "WASH");
            }
        }

        return fixtures;
    }
}
'@
    'Fixtures.cs' = @'
namespace SeedGenerator;

internal sealed record FixtureRow(string Table, string[] Columns, string[] Values);

internal sealed class Fixtures
{
    private readonly List<FixtureRow> rows = [];
    public IReadOnlyList<FixtureRow> Rows => rows;

    // GroupBy preserves the first occurrence of each table in the generator's dependency order.
    public IEnumerable<IGrouping<string, FixtureRow>> InsertionOrder => rows.GroupBy(row => row.Table);

    public void Add(string table, string columns, params string[] values)
    {
        var fields = columns.Split(' ');
        if (fields.Length != values.Length) throw new InvalidOperationException(table);
        rows.Add(new FixtureRow(table, fields, values));
    }
}
'@
    'Program.cs' = @'
using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using SeedGenerator;
using Serilog;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var paths = ProjectPaths.Discover();
var services = new ServiceCollection();
services.AddSingleton(paths);
services.AddSingleton<ILogger>(_ => new LoggerConfiguration()
    .WriteTo.File(Path.Combine(paths.LogDirectory, "SeedGenerator-.log"),
        rollingInterval: RollingInterval.Day, retainedFileCountLimit: 14, shared: true)
    .CreateLogger());
services.AddSingleton<DataGenerator>();
services.AddSingleton<SeedScript>();
services.AddSingleton<SeedDatabase>();
services.AddSingleton<DatabaseBrowser>();
services.AddSingleton<Application>();

await using var provider = services.BuildServiceProvider(new ServiceProviderOptions
{
    ValidateOnBuild = true,
    ValidateScopes = true
});
return await provider.GetRequiredService<Application>().RunAsync(args);
'@
    'ProjectPaths.cs' = @'
namespace SeedGenerator;

internal sealed record ProjectPaths(string Root)
{
    public string DatabaseFile => Path.Combine(Root, "src", "App_Data", "alphadb.mdf");
    public string LogDirectory => Path.Combine(Root, "logs");

    public static ProjectPaths Discover()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder != null && !File.Exists(Path.Combine(folder.FullName, "AlphaCarDetailing.slnx")))
            folder = folder.Parent;
        if (folder == null) throw new InvalidOperationException("Run the utility inside the Alpha solution.");
        return new ProjectPaths(folder.FullName);
    }
}
'@
    'SeedDatabase.cs' = @'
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
                DataSource = @"(localdb)\MSSQLLocalDB", AttachDBFilename = file,
                IntegratedSecurity = true, TrustServerCertificate = true, ConnectTimeout = 10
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
'@
    'SeedGenerator.csproj' = @'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.Extensions.DependencyInjection" />
    <PackageReference Include="Bogus" />
    <PackageReference Include="Spectre.Console" />
    <PackageReference Include="Microsoft.Data.SqlClient" />
    <PackageReference Include="System.Security.Cryptography.Pkcs" />
    <PackageReference Include="Serilog" />
    <PackageReference Include="Serilog.Sinks.File" />
  </ItemGroup>
</Project>
'@
    'SeedScript.cs' = @'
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
'@
}

$stage = Join-Path $PSScriptRoot ('.seed-build-' + [guid]::NewGuid().ToString('N'))
$backup = Join-Path $root ('logs\SeedGenerator-backup-' + [guid]::NewGuid().ToString('N'))
$stagedProject = Join-Path $stage 'SeedGenerator.csproj'
$published = $false
$modified = @()
[void][IO.Directory]::CreateDirectory($stage)
Push-Location -LiteralPath $root
try {
    foreach ($source in $sources.GetEnumerator()) {
        [IO.File]::WriteAllText((Join-Path $stage $source.Key), $source.Value + [Environment]::NewLine, $encoding)
    }
    [IO.File]::WriteAllText((Join-Path $stage 'Directory.Packages.props'),$updated[$packages],$encoding)
    $restoreArgs = @('restore',$stagedProject,'-m:1')
    if ($PackageSource) { $restoreArgs += @('--source',$PackageSource) }
    & dotnet @restoreArgs
    if ($LASTEXITCODE -ne 0) { throw 'Package restore failed.' }
    & dotnet build $stagedProject --no-restore -c Release -m:1 -p:UseSharedCompilation=false
    if ($LASTEXITCODE -ne 0) { throw 'SeedGenerator build failed.' }
    [void][IO.Directory]::CreateDirectory($backup)
    foreach ($file in $original.Keys) {
        if ([Convert]::ToBase64String([IO.File]::ReadAllBytes($file)) -ne [Convert]::ToBase64String($original[$file])) {
            throw "File changed during build: $file"
        }
        Copy-Item -LiteralPath $file -Destination $backup
    }
    $publish = Join-Path $stage 'publish-source'
    [void][IO.Directory]::CreateDirectory($publish)
    foreach ($name in $sources.Keys) {
        Copy-Item -LiteralPath (Join-Path $stage $name) -Destination $publish
    }
    [IO.Directory]::Move($publish,$target)
    $published = $true
    foreach ($file in $updated.Keys) {
        $modified += $file
        [IO.File]::WriteAllText($file,$updated[$file],$encoding)
    }
    & dotnet sln $solution list
    if ($LASTEXITCODE -ne 0) { throw 'Solution check failed.' }
    if (Test-Path -LiteralPath $legacy) {
        if ((Get-Item -LiteralPath $legacy).Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Unexpected linked project.' }
        [IO.Directory]::Move($legacy,(Join-Path $backup $oldName))
    }
}
catch {
    foreach ($file in $modified) { [IO.File]::WriteAllBytes($file,$original[$file]) }
    if ($published) { [IO.Directory]::Move($target,(Join-Path $backup 'IncompleteSeedGenerator')) }
    throw
}
finally {
    Pop-Location
    $resolved = (Resolve-Path -LiteralPath $stage).ProviderPath
    if ((Split-Path -Parent $resolved) -eq $PSScriptRoot -and (Split-Path -Leaf $resolved) -match '^\.seed-build-[a-f0-9]{32}$') {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
Write-Host "Created $target"
Write-Host "Backup: $backup"
Write-Host "From $root run: dotnet run --project tools\SeedGenerator"
Write-Host 'Commands: preview, export-sql, apply, browse. Use --help for options.'
