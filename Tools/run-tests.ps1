# Runs the EditMode tests in batchmode and prints the totals. Unity must be closed first.
. "$PSScriptRoot\Find-Unity.ps1"
$unity = Find-HalfSeenUnity
$project = Split-Path $PSScriptRoot -Parent
New-Item -ItemType Directory -Force "$project\Logs" | Out-Null
$results = "$project\Logs\editmode-results.xml"
$p = Start-Process $unity -ArgumentList @('-batchmode', '-projectPath', $project, '-runTests', '-testPlatform', 'EditMode',
    '-testResults', $results, '-logFile', "$project\Logs\tests.log") -PassThru
$null = $p.WaitForExit(900000)
$r = ([xml](Get-Content $results)).'test-run'
"tests total=$($r.total) passed=$($r.passed) failed=$($r.failed)"
