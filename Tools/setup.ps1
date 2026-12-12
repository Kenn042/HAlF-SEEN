# First run on a new computer, after cloning: imports packages, builds the scenes, materials and fonts,
# bakes the light and makes a development build. Takes 15-40 minutes the first time (shader compile).
# Unity must be closed.
$project = Split-Path $PSScriptRoot -Parent
Set-Location $project
if (-not (Get-Command git -ErrorAction SilentlyContinue)) { throw "Git is not on PATH. Unity needs it to download the FishNet package." }
& "$PSScriptRoot\run-unity.ps1" -Method 'HalfSeen.Editor.NetworkSceneBuilder.CreateNetworkScenes' -Log 'Logs\setup-scenes.log' -IdleMinutes 6
& "$PSScriptRoot\run-unity.ps1" -Method 'HalfSeen.Editor.Art.ArtLighting.BakeLighting' -Log 'Logs\setup-bake.log' -IdleMinutes 10
& "$PSScriptRoot\run-tests.ps1"
& "$PSScriptRoot\run-unity.ps1" -Method 'HalfSeen.Editor.NetworkSceneBuilder.BuildDevelopment' -Log 'Logs\setup-build.log' -Extra '-buildTarget','Win64' -IdleMinutes 6
Select-String "$project\Logs\setup-*.log" -Pattern 'error CS|\[HALF-SEEN\] (Build|Laser paths|Bake|Create Network)' | ForEach-Object { $_.Line } | Select-Object -Unique
