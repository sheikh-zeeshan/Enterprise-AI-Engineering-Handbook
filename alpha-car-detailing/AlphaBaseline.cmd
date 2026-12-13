@echo off
setlocal DisableDelayedExpansion
set "ALPHA_SCRIPT=%~f0"
set "ALPHA_MODE=%~1"
if not "%~2"=="" exit /b 2
powershell.exe -NoLogo -NoProfile -Command "$ErrorActionPreference='Stop'; try { $body=[IO.File]::ReadAllText($env:ALPHA_SCRIPT).Replace([string][char]13,''); $marker='# BEGIN ALPHA POWERSHELL'+[char]10; & ([ScriptBlock]::Create($body.Substring($body.IndexOf($marker)+$marker.Length))) } catch { [Console]::Error.WriteLine($_.Exception.Message); exit 1 }"
exit /b %errorlevel%
# BEGIN ALPHA POWERSHELL
# Windows PowerShell 5.1. All paths are relative to the companion repository.
$ErrorActionPreference = 'Stop'
$root = Split-Path -LiteralPath $env:ALPHA_SCRIPT
Set-Location -LiteralPath $root
$mode = $env:ALPHA_MODE
if (!$mode) { $mode = 'create' }

if ($mode -eq 'help') {
    Write-Host @'
AlphaBaseline.cmd [create|build|test|run|seed|help]
  create   Scaffold missing projects, register them, restore, build and test (default).
  build    Restore and build the solution in Release.
  test     Build and run the baseline tests in Release.
  run      Start the Booking API using .env. Press Ctrl+C to stop.
  seed     Preview deterministic UC-01.01 fixtures. No database writes.
'@
    return
}
if ($mode -notin 'create','build','test','run','seed') { throw 'Unknown command. Run AlphaBaseline.cmd help.' }

function Invoke-DotNet {
    & dotnet @args
    if ($LASTEXITCODE -ne 0) { throw "dotnet $($args -join ' ') failed (exit $LASTEXITCODE)." }
}

foreach ($file in 'global.json','Directory.Build.props','Directory.Packages.props','.editorconfig','.gitignore') {
    if (!(Test-Path -LiteralPath $file -PathType Leaf)) { throw "Missing $file in $root." }
}
$sdk = & dotnet --version
if ($LASTEXITCODE -ne 0 -or $sdk -notmatch '^10\.') { throw 'Install the .NET 10 SDK selected by global.json.' }

$solution = 'AlphaCarDetailing.sln'
$prefix = 'AlphaCarDetailing.Booking'
$services = 'src/Services/Booking'
$tests = 'tests/Services/Booking'
$apiProject = "$services/$prefix.Api/$prefix.Api.csproj"
$seedName = 'AlphaCarDetailing.SeedGenerator'
$seedProject = "tools/$seedName/$seedName.csproj"
$utf8 = New-Object System.Text.UTF8Encoding($false)

function Read-LocalEnvironment {
    if (!(Test-Path -LiteralPath '.env')) { throw 'Run the create command first to initialize .env.' }
    foreach ($line in [IO.File]::ReadAllLines((Join-Path $root '.env'))) {
        if ($line -match '^\s*(#|$)') { continue }
        if ($line -notmatch '^\s*([A-Za-z_][A-Za-z0-9_]*)\s*=(.*)$') { throw 'Invalid .env line. Use NAME=value.' }
        $name = $Matches[1]
        $value = $Matches[2].Trim()
        if ([Environment]::GetEnvironmentVariable($name) -eq $null) {
            [Environment]::SetEnvironmentVariable($name, $value, 'Process')
        }
    }
}

switch ($mode) {
    'build' { Invoke-DotNet build $solution -c Release; return }
    'test'  { Invoke-DotNet test $solution -c Release; return }
    'run'   { Read-LocalEnvironment; Invoke-DotNet run --project $apiProject --no-launch-profile; return }
    'seed'  { Read-LocalEnvironment; Invoke-DotNet run --project $seedProject; return }
}

# Build each new project privately before publishing its directory. An interrupted
# restore can be retried with build/test or by repeating create.
$projectFiles = New-Object 'System.Collections.Generic.List[string]'
function New-BaselineProject {
    param([string]$Parent, [string]$Name, [string]$Template,
          [string[]]$References, [string[]]$Packages,
          [hashtable]$Sources, [string[]]$Folders)
    $directory = Join-Path (Join-Path $root $Parent) $Name
    $file = Join-Path $directory "$Name.csproj"
    $projectFiles.Add($file)
    if (Test-Path -LiteralPath $file -PathType Leaf) {
        Write-Host "Keeping existing $Name"
        return
    }
    if (Test-Path -LiteralPath $directory) { throw "An incomplete project already occupies $directory. Inspect it before retrying." }
    $staging = Join-Path $stageRoot $Name
    Invoke-DotNet new $Template --name $Name --output $staging --framework net10.0 --no-restore

    # The target framework and compiler settings come from Directory.Build.props.
    # PackageReference items use versions from Directory.Packages.props.
    $project = New-Object System.Xml.XmlDocument
    $project.Load((Join-Path $staging "$Name.csproj"))
    $project.DocumentElement.RemoveAll()
    $project.DocumentElement.SetAttribute('Sdk', $(if ($Template -eq 'web') { 'Microsoft.NET.Sdk.Web' } else { 'Microsoft.NET.Sdk' }))
    $properties = $project.CreateElement('PropertyGroup')
    if ($Template -eq 'console') { $properties.InnerXml = '<OutputType>Exe</OutputType>' }
    if ($Template -eq 'xunit') { $properties.InnerXml = '<IsTestProject>true</IsTestProject><IsPackable>false</IsPackable>' }
    if ($properties.HasChildNodes) { [void]$project.DocumentElement.AppendChild($properties) }
    $items = $project.CreateElement('ItemGroup')
    foreach ($reference in $References) {
        $item = $project.CreateElement('ProjectReference')
        $item.SetAttribute('Include', $reference)
        [void]$items.AppendChild($item)
    }
    foreach ($package in $Packages) {
        $item = $project.CreateElement('PackageReference')
        $item.SetAttribute('Include', $package)
        if ($package -eq 'xunit.runner.visualstudio') { $item.SetAttribute('PrivateAssets','all') }
        [void]$items.AppendChild($item)
    }
    if ($items.HasChildNodes) { [void]$project.DocumentElement.AppendChild($items) }
    $project.Save((Join-Path $staging "$Name.csproj"))
    foreach ($sample in 'Class1.cs','UnitTest1.cs') {
        $samplePath = Join-Path $staging $sample
        if (Test-Path -LiteralPath $samplePath) { Remove-Item -LiteralPath $samplePath }
    }
    foreach ($folder in $Folders) {
        [void][IO.Directory]::CreateDirectory((Join-Path $staging $folder))
        [IO.File]::WriteAllText((Join-Path $staging "$folder/.gitkeep"), '', $utf8)
    }
    foreach ($source in $Sources.Keys) {
        $path = Join-Path $staging $source
        [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($path))
        [IO.File]::WriteAllText($path, $Sources[$source].TrimEnd() + [char]10, $utf8)
    }
    [void][IO.Directory]::CreateDirectory((Split-Path -LiteralPath $directory))
    [IO.Directory]::Move($staging, $directory)
}

$testPackages = @('Microsoft.NET.Test.Sdk','xunit','xunit.runner.visualstudio')
$domainRef = "../$prefix.Domain/$prefix.Domain.csproj"
$appRef = "../$prefix.Application/$prefix.Application.csproj"
$infraRef = "../$prefix.Infrastructure/$prefix.Infrastructure.csproj"
$testToService = "../../../../$services"
if (Test-Path -LiteralPath 'src/BuildingBlocks/AlphaCarDetailing.BuildingBlocks.Domain') {
    throw 'This checkout still contains the old Booking implementation. Run create in the prepared companion checkout.'
}
if (!(Test-Path -LiteralPath '.env')) {
    [IO.File]::WriteAllLines((Join-Path $root '.env'), [string[]]@(
        '# Local development. Existing shell variables take precedence.',
        'ASPNETCORE_ENVIRONMENT=Development',
        'ASPNETCORE_URLS=http://localhost:5080',
        'ALPHA_SEED=101'
    ), $utf8)
}
$stageRoot = Join-Path $root ('.alpha-scaffold-' + [Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($stageRoot)
try {
    New-BaselineProject $services "$prefix.Domain" classlib @() @() @{
        'Bookings/VehicleRegistrationNumber.cs' = @'
namespace AlphaCarDetailing.Booking.Domain.Bookings;

public sealed record VehicleRegistrationNumber
{
    public string Value { get; }

    public VehicleRegistrationNumber(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value.Trim().ToUpperInvariant();
        if (Value.Length > 20)
        {
            throw new ArgumentOutOfRangeException(nameof(value), "Maximum length is 20.");
        }
    }
}
'@
    } @()
    New-BaselineProject $services "$prefix.Application" classlib @($domainRef) @() @{} @('Features/Bookings/CreateBooking')
    New-BaselineProject $services "$prefix.Infrastructure" classlib @($appRef,$domainRef) @() @{} @('Persistence/Configurations')
    New-BaselineProject $services "$prefix.Api" web @($appRef,$infraRef) @() @{
        'Program.cs' = @'
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHealthChecks();
var app = builder.Build();
app.MapHealthChecks("/health");
app.Run();

public partial class Program { }
'@
    } @('Features/Bookings/CreateBooking')
    New-BaselineProject $tests "$prefix.UnitTests" xunit @("$testToService/$prefix.Domain/$prefix.Domain.csproj") $testPackages @{
        'VehicleRegistrationTests.cs' = @'
using AlphaCarDetailing.Booking.Domain.Bookings;
using Xunit;

namespace AlphaCarDetailing.Booking.UnitTests;

public class VehicleRegistrationTests
{
    [Fact]
    public void Normalizes_registration_for_comparison() =>
        Assert.Equal("LEA-1234", new VehicleRegistrationNumber(" lea-1234 ").Value);

    [Theory]
    [InlineData(" ")]
    [InlineData("123456789012345678901")]
    public void Rejects_invalid_registrations(string input) =>
        Assert.ThrowsAny<ArgumentException>(() => new VehicleRegistrationNumber(input));
}
'@
    } @()
    New-BaselineProject $tests "$prefix.ComponentTests" xunit @("$testToService/$prefix.Api/$prefix.Api.csproj") ($testPackages + 'Microsoft.AspNetCore.Mvc.Testing') @{
        'HealthEndpointTests.cs' = @'
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace AlphaCarDetailing.Booking.ComponentTests;

public class HealthEndpointTests
{
    [Fact]
    public async Task Booking_host_reports_healthy()
    {
        using var host = new WebApplicationFactory<Program>();
        using var client = host.CreateClient();
        using var response = await client.GetAsync("/health");
        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }
}
'@
    } @()
    New-BaselineProject $tests "$prefix.ArchitectureTests" xunit @() $testPackages @{
        'LayerDependencyTests.cs' = @'
using System.Xml.Linq;
using Xunit;

namespace AlphaCarDetailing.Booking.ArchitectureTests;

public class LayerDependencyTests
{
    [Theory]
    [InlineData("Domain", "")]
    [InlineData("Application", "Domain")]
    [InlineData("Infrastructure", "Application Domain")]
    [InlineData("Api", "Application Infrastructure")]
    public void Booking_project_references_follow_the_layer_rules(string layer, string allowedLayers)
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root != null && !File.Exists(Path.Combine(root.FullName, "AlphaCarDetailing.sln")))
        {
            root = root.Parent;
        }

        Assert.NotNull(root);
        var services = Path.Combine(root.FullName, "src", "Services", "Booking");
        string ProjectPath(string name) => Path.Combine(services,
            $"AlphaCarDetailing.Booking.{name}", $"AlphaCarDetailing.Booking.{name}.csproj");
        var path = ProjectPath(layer);
        var project = XDocument.Load(path);
        var allowed = allowedLayers.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(ProjectPath);
        foreach (var reference in project.Descendants("ProjectReference"))
        {
            var include = (string?)reference.Attribute("Include");
            Assert.False(string.IsNullOrWhiteSpace(include));
            Assert.Contains(Path.GetFullPath(include!, Path.GetDirectoryName(path)!), allowed);
        }
    }
}
'@
    } @()
    New-BaselineProject 'tools' $seedName console @() @('Bogus','Spectre.Console') @{
        'Program.cs' = @'
using System.Text.Json;
using Bogus;
using Spectre.Console;

if (!int.TryParse(Environment.GetEnvironmentVariable("ALPHA_SEED") ?? "101", out var seed))
{
    Console.Error.WriteLine("ALPHA_SEED must be an integer.");
    return 2;
}

var faker = new Faker("en") { Random = new Randomizer(seed) };
var customer = new { Id = "CUSTOMER-01", Name = faker.Name.FullName() };
var vehicle = new { Id = "VEHICLE-01", CustomerId = customer.Id, Registration = "LEA-1234" };
var station = new { Id = "STATION-01", Name = "Alpha Central", BayId = "BAY-01" };
var service = new { Id = "SERVICE-01", Name = "Exterior wash", DurationMinutes = 30 };
var staffing = new
{
    Id = "STAFF-01", Name = faker.Name.FullName(), StationId = station.Id,
    station.BayId, ServiceId = service.Id, ShiftStartUtc = "2030-01-15T08:00:00Z",
    ShiftEndUtc = "2030-01-15T16:00:00Z"
};
var fixtures = new { customer, vehicle, station, service, staffing };
AnsiConsole.Create(new AnsiConsoleSettings { Out = new AnsiConsoleOutput(Console.Error) })
    .MarkupLine("[green]UC-01.01 fixture preview[/] (JSON on stdout)");
Console.WriteLine(JsonSerializer.Serialize(fixtures, new JsonSerializerOptions { WriteIndented = true }));
return 0;
'@
    } @()
}
finally {
    $resolvedStage = (Resolve-Path -LiteralPath $stageRoot).ProviderPath
    if ((Split-Path -LiteralPath $resolvedStage) -eq $root -and
        (Split-Path $resolvedStage -Leaf) -match '^\.alpha-scaffold-[0-9a-f]{32}$') {
        Remove-Item -LiteralPath $resolvedStage -Recurse -Force
    }
}

if (!(Test-Path -LiteralPath $solution)) { Invoke-DotNet new sln -n AlphaCarDetailing --format sln }
# Retire only the three obsolete draft entries. Their old test sources stay on disk.
$members = & dotnet sln $solution list
if ($LASTEXITCODE -ne 0) { throw "Could not list $solution." }
$members = @($members | ForEach-Object { $_.Trim().Replace('\','/') })
foreach ($legacy in @(
    'src/BuildingBlocks/AlphaCarDetailing.BuildingBlocks.Domain/AlphaCarDetailing.BuildingBlocks.Domain.csproj',
    "$tests/$prefix.Domain.Tests/$prefix.Domain.Tests.csproj",
    "$tests/$prefix.IntegrationTests/$prefix.IntegrationTests.csproj"
)) {
    if ($members -contains $legacy) { Invoke-DotNet sln $solution remove $legacy }
}
Invoke-DotNet sln $solution add @projectFiles
Invoke-DotNet restore $solution
Invoke-DotNet build $solution -c Release --no-restore
Invoke-DotNet test $solution -c Release --no-build
Write-Host 'Baseline ready. Use AlphaBaseline.cmd run or AlphaBaseline.cmd seed.'
