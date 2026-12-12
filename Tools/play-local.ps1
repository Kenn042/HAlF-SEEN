param([int] $Windows = 2, [int] $Width = 1280, [int] $Height = 720)
# Opens a host and (Windows-1) joiners of the development build on this PC, for a quick local round.
# The auto host/join flags exist only in the development build.
$project = Split-Path $PSScriptRoot -Parent
$exe = "$project\Builds\HALF-SEEN-Dev\HALF-SEEN.exe"
if (-not (Test-Path $exe)) { throw "No build at $exe. Run Tools\setup.ps1 or Tools > HALF-SEEN > Build Windows (Development) first." }
$size = @('-screen-fullscreen', '0', '-screen-width', "$Width", '-screen-height', "$Height")
Start-Process $exe -ArgumentList ($size + @('-hs-host', "$Windows"))
Start-Sleep 5
for ($i = 1; $i -lt $Windows; $i++) { Start-Process $exe -ArgumentList ($size + @('-hs-join', '127.0.0.1')); Start-Sleep 2 }
