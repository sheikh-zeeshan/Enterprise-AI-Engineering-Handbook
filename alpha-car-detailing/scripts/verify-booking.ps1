# Run on a Windows development machine with SQL Server LocalDB and .NET 10.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$id = 'BookingProof' + [guid]::NewGuid().ToString('N')
$stage = Join-Path $env:TEMP $id
$instance = "(localdb)\$id"
$priorConnection = $env:ALPHA_SQL_CONNECTION
$priorTests = $env:BOOKING_TEST_SQL
function Check([string]$step) {
    if ($LASTEXITCODE) { throw "$step exited $LASTEXITCODE" }
}
function Query([string]$statement) {
    $cmd = $db.CreateCommand()
    $cmd.CommandText = $statement
    $cmd.ExecuteScalar()
}
Push-Location $root
try {
    New-Item -ItemType Directory -Path "$stage\src\App_Data" | Out-Null
    Copy-Item AlphaCarDetailing.slnx $stage
    Copy-Item tools/SeedGenerator/bin/Release/net10.0 "$stage\bin" -Recurse
    sqllocaldb create $id -s
    Check 'LocalDB'
    $server = "Server=$instance;Integrated Security=true;TrustServerCertificate=true"
    $db = New-Object System.Data.SqlClient.SqlConnection "$server;Database=master"
    $db.Open()
    $file = "$stage\src\App_Data\alphadb.mdf".Replace("'","''")
    Query "CREATE DATABASE [$id] ON PRIMARY (NAME=Fixture, FILENAME=N'$file')"
    $db.ChangeDatabase($id)
    $env:ALPHA_SQL_CONNECTION = "$server;Database=$id"
    $migration = Get-Content database/migrations/001-retail-booking.sql -Raw
    Query $migration
    Query $migration
    Query (Get-Content database/verify/001-baseline.sql -Raw)
    foreach ($mode in 'preview','apply','apply') {
        $output = dotnet "$stage\bin\SeedGenerator.dll" $mode --date 2030-01-15 --seed 101 --count 6
        Check $mode
        $output | Select-Object -Last 1
        $count = Query 'SELECT COUNT(*) FROM customer.AccountVehicle'
        if ($mode -eq 'preview' -and $count -ne 0) { throw 'Preview wrote data' }
        if ($mode -eq 'apply' -and $count -ne 6) { throw 'Expected six linked vehicles' }
    }
    if ($output[-1] -notmatch 'Committed 0 new rows') { throw 'Repeat seed changed fixtures' }
    Query (Get-Content database/verify/001-baseline.sql -Raw)
    $env:BOOKING_TEST_SQL = $env:ALPHA_SQL_CONNECTION
    dotnet test AlphaCarDetailing.slnx -c Release --no-build -m:1
    Check 'Release tests'
}
finally {
    $env:ALPHA_SQL_CONNECTION = $priorConnection
    $env:BOOKING_TEST_SQL = $priorTests
    if ($db) { $db.Dispose() }
    Pop-Location
    sqllocaldb stop $id
    sqllocaldb delete $id
    if ($stage -eq (Join-Path $env:TEMP $id) -and $id -match '^BookingProof[a-f0-9]{32}$') {
        Remove-Item -LiteralPath $stage -Recurse -Force
    }
}
