# Finds the Unity editor that matches ProjectSettings/ProjectVersion.txt.
# Order: $env:HALFSEEN_UNITY, then the default Unity Hub install folders.
function Find-HalfSeenUnity {
    $project = Split-Path $PSScriptRoot -Parent
    if ($env:HALFSEEN_UNITY -and (Test-Path $env:HALFSEEN_UNITY)) { return $env:HALFSEEN_UNITY }
    $version = (Select-String "$project\ProjectSettings\ProjectVersion.txt" -Pattern '^m_EditorVersion: (.+)$').Matches[0].Groups[1].Value.Trim()
    $roots = @("$env:ProgramFiles\Unity\Hub\Editor", "${env:ProgramFiles(x86)}\Unity\Hub\Editor", "$env:LOCALAPPDATA\Unity\Hub\Editor", 'D:\Unity\Hub\Editor')
    foreach ($root in $roots) {
        $exe = Join-Path $root "$version\Editor\Unity.exe"
        if (Test-Path $exe) { return $exe }
    }
    throw "Unity $version not found. Install it with Unity Hub, or set `$env:HALFSEEN_UNITY to the full path of Unity.exe."
}
