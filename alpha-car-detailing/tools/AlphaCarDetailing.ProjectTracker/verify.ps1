$ErrorActionPreference = 'Stop'
$planning = Resolve-Path "$PSScriptRoot\..\..\..\planning"
$original = Join-Path $planning 'task-board.json'
$copy = Join-Path $env:TEMP ("Tracker-" + [guid]::NewGuid().ToString('N') + ".json")
$tool = "$PSScriptRoot\bin\Release\net10.0\AlphaCarDetailing.ProjectTracker.dll"
try {
    Copy-Item $original $copy
    $tasks = dotnet $tool --board $copy list
    if ($LASTEXITCODE -or $tasks.Count -ne 20) { throw 'List failed' }
    dotnet $tool --board $copy show P1-05
    if ($LASTEXITCODE) { throw 'Show failed' }
    dotnet $tool --board $copy set-status P1-20 --status Done --evidence smoke
    if ($LASTEXITCODE) { throw 'Update failed' }
    $before = Get-FileHash $copy
    $lock = [IO.File]::Open($copy, 'Open', 'Read', 'Read')
    try {
        dotnet $tool --board $copy set-status P1-20 --status Blocked --evidence denied
        if (!$LASTEXITCODE) { throw 'Expected a failed replace' }
    }
    finally { $lock.Dispose() }
    if ((Get-FileHash $copy).Hash -ne $before.Hash) { throw 'Failed write changed board' }
    # Exercise the real HTML import code without touching browser storage.
    @'
const fs = require('node:fs'), vm = require('node:vm'), assert = require('node:assert/strict');
const [planner, original, copy] = process.argv.slice(2);
const html = fs.readFileSync(planner,'utf8');
const scope = {confirm:()=>true, save(){}, go(){}, alert:msg=>{throw Error(msg)}};
const setup = html.slice(html.indexOf('const defaultDone'),html.indexOf('data=preparePlan(JSON.parse'));
const restore = html.match(/async function restore\(el\)[^\n]+/)[0];
vm.runInNewContext(setup + '\n' + restore, scope);
const records = JSON.parse(fs.readFileSync(original,'utf8'));
const task = records.find(item=>item.name.startsWith('P1-20 '));
task.status = 3;
task.notes = task.notes ? task.notes + '\nsmoke' : 'smoke';
const input = fs.readFileSync(copy,'utf8');
assert.deepEqual(JSON.parse(input),records);
scope.restore({files:[{text:async()=>input}]}).then(()=>{
    assert.equal(scope.data.find(item=>item.name===task.name).notes,task.notes);
    console.log('Planner round-trip passed');
});
'@ | node - "$planning\Alpha-Baseline-Planner.html" $original $copy
    if ($LASTEXITCODE) { throw 'Planner import failed' }
}
finally { Remove-Item -LiteralPath $copy -ErrorAction SilentlyContinue }
