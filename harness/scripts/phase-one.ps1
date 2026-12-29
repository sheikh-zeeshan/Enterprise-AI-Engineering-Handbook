param([Parameter(Mandatory)][string]$Revision)
$ErrorActionPreference = 'Stop'
$repo = Resolve-Path "$PSScriptRoot\..\.."
$sha = git -C $repo rev-parse --verify "$Revision^{commit}"
if ($LASTEXITCODE) { throw 'Unknown revision' }
$run = Join-Path $env:TEMP ("AlphaRun-" + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory $run | Out-Null
Write-Host "Validator evidence: $run"
$checkout = Join-Path $run checkout
git clone -q --no-local --no-checkout $repo $checkout
if ($LASTEXITCODE) { throw 'Clone failed' }
git -C $checkout checkout -q --detach $sha
if ($LASTEXITCODE) { throw 'Checkout failed' }
Push-Location "$checkout\alpha-car-detailing"
try {
    $sha | Set-Content "$run\revision.txt"
    $checks = @(
        '.\AlphaBaseline.cmd build',
        'dotnet format AlphaCarDetailing.slnx --verify-no-changes --no-restore',
        '.\scripts\instructions\validate-instructions.ps1',
        '.\scripts\skills\validate-skills.ps1',
        '.\scripts\verify-booking.ps1'
    )
    foreach ($command in $checks) {
        $log = Join-Path $run "step-$($checks.IndexOf($command)).log"
        $process = Start-Process powershell.exe -NoNewWindow -Wait -PassThru -ArgumentList @(
            '-NoProfile', '-ExecutionPolicy', 'Bypass', '-Command',
            " `"& { `$ErrorActionPreference='Stop'; $command; exit `$LASTEXITCODE }`""
        ) -RedirectStandardOutput $log -RedirectStandardError "$log.err"
        $code = $process.ExitCode
        "$command => $code ($log)" | Tee-Object -FilePath "$run\commands.txt" -Append
        if ($code) { throw "Failed check, see $log" }
    }
    Select-String 'Passed!' $log | ForEach-Object { $_.Line }
    $changes = git status --porcelain
    if ($LASTEXITCODE -or $changes) { throw "Checkout changed: $changes" }
}
finally { Pop-Location }
