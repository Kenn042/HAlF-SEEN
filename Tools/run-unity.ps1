param(
    [Parameter(Mandatory)] [string] $Method,
    [Parameter(Mandatory)] [string] $Log,
    [string[]] $Extra = @(),
    [int] $IdleMinutes = 3,
    [int] $Tries = 3
)
# Runs a static Editor method in Unity batchmode for this project, e.g.
#   .\Tools\run-unity.ps1 -Method HalfSeen.Editor.NetworkSceneBuilder.CreateNetworkScenes -Log Logs\compile.log
# Restarts Unity if it sits idle (known bee_backend IPC hang). Unity must be closed first.
. "$PSScriptRoot\Find-Unity.ps1"
$unity = Find-HalfSeenUnity
$project = Split-Path $PSScriptRoot -Parent
Set-Location $project
New-Item -ItemType Directory -Force (Split-Path "$project\$Log" -Parent) | Out-Null

function Get-TreeCpu([int] $rootId) {
    $all = Get-CimInstance Win32_Process
    $ids = @($rootId); $grew = $true
    while ($grew) {
        $more = @($all | Where-Object { $ids -contains $_.ParentProcessId -and $ids -notcontains $_.ProcessId } | ForEach-Object ProcessId)
        $grew = $more.Count -gt 0; $ids += $more
    }
    $cpu = 0.0
    foreach ($x in ($all | Where-Object { $ids -contains $_.ProcessId })) { $cpu += ($x.KernelModeTime + $x.UserModeTime) / 1e7 }
    return @{ Ids = $ids; Cpu = $cpu }
}

for ($try = 1; $try -le $Tries; $try++) {
    if (Get-Process Unity -ErrorAction SilentlyContinue) { "Unity is already running; close it first."; exit 2 }
    Get-ChildItem Library\Bee -File -Filter '*SkipCompile*' -ErrorAction SilentlyContinue | Remove-Item -Force
    $unityArgs = @('-batchmode', '-quit', '-projectPath', $project, '-executeMethod', $Method, '-logFile', "$project\$Log") + $Extra
    $p = Start-Process -FilePath $unity -ArgumentList $unityArgs -PassThru
    $null = $p.Handle
    $start = Get-Date; $idleSince = $null; $lastCpu = -1
    while (-not $p.WaitForExit(20000)) {
        $tree = Get-TreeCpu $p.Id
        $logTime = (Get-Item "$project\$Log" -ErrorAction SilentlyContinue).LastWriteTime
        $busy = ($tree.Cpu - $lastCpu) -ge 1 -or ($logTime -and $logTime -gt (Get-Date).AddSeconds(-25))
        $lastCpu = $tree.Cpu
        if ($busy) { $idleSince = $null } elseif (-not $idleSince) { $idleSince = Get-Date }
        if ($idleSince -and ((Get-Date) - $idleSince).TotalMinutes -ge $IdleMinutes) {
            "try $try`: idle for $IdleMinutes min after $([int]((Get-Date)-$start).TotalMinutes) min - restarting"
            foreach ($id in ($tree.Ids | Sort-Object -Descending)) { Stop-Process -Id $id -Force -Confirm:$false -ErrorAction SilentlyContinue }
            Start-Sleep 3
            break
        }
    }
    if ($p.HasExited) {
        "try $try`: exit=$($p.ExitCode) after $([int]((Get-Date)-$start).TotalSeconds)s"
        exit $p.ExitCode
    }
}
"gave up after $Tries tries"
exit 3
