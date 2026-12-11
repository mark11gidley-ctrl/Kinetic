$ErrorActionPreference = 'Stop'

function Get-ArenaEditorVersion([string]$EditorPath) {
    $folder = Split-Path -Leaf (Split-Path -Parent (Split-Path -Parent $EditorPath))
    if ($folder -match '^6000\.\d+\.\d+[abfp]\d+$') { return $folder }
    $product = [System.Diagnostics.FileVersionInfo]::GetVersionInfo($EditorPath).ProductVersion
    if ($product -match '(6000\.\d+\.\d+[abfp]\d+)') { return $Matches[1] }
    throw "Cannot determine the Unity version at $EditorPath. Select an editor installed through Unity Hub."
}

function Resolve-ArenaEditor {
    param([string]$ProjectRoot,[string]$UnityPath,[string]$EditorRoot,[ValidateSet("6000.6","6000.7")][string]$EditorFamily)
    $config = Get-Content -LiteralPath (Join-Path $ProjectRoot 'Tools/editor-compatibility.json') -Raw | ConvertFrom-Json
    $family = if ($EditorFamily) { $EditorFamily } else { [string]$config.preferredEditorFamily }
    $explicit = if ($UnityPath) { $UnityPath } elseif ($env:UNITY_EXE) { $env:UNITY_EXE } else { $null }
    if ($explicit) {
        if (-not (Test-Path -LiteralPath $explicit -PathType Leaf)) { throw "Unity.exe was not found: $explicit" }
        $resolved = (Resolve-Path -LiteralPath $explicit).Path
        $version = Get-ArenaEditorVersion $resolved
        if (-not $version.StartsWith($family + '.')) { throw "This builder targets Unity $family.x; the selected editor is $version. Select a $family editor with -UnityPath." }
        return $resolved
    }
    $roots = @($EditorRoot,$env:UNITY_HUB_EDITOR_ROOT)
    foreach ($base in @($env:ProgramFiles,${env:ProgramFiles(x86)},$env:LOCALAPPDATA)) {
        if ($base) { $roots += Join-Path $base 'Unity/Hub/Editor' }
    }
    $candidates = @()
    foreach ($root in @($roots | Where-Object { $_ } | Select-Object -Unique)) {
        if (-not (Test-Path -LiteralPath $root -PathType Container)) { continue }
        foreach ($folder in Get-ChildItem -LiteralPath $root -Directory) {
            if ($folder.Name -notmatch ('^' + [regex]::Escape($family) + '\.(\d+)([abfp])(\d+)$')) { continue }
            $patch=[int]$Matches[1];$channel=@{a=0;b=1;f=2;p=3}[$Matches[2]];$revision=[int]$Matches[3]
            $exe=Join-Path $folder.FullName 'Editor/Unity.exe'
            if (Test-Path -LiteralPath $exe -PathType Leaf) { $candidates += [pscustomobject]@{Path=$exe;Patch=$patch;Channel=$channel;Revision=$revision} }
        }
    }
    $selected=$candidates | Sort-Object -Property @{Expression='Patch';Descending=$true},@{Expression='Channel';Descending=$true},@{Expression='Revision';Descending=$true} | Select-Object -First 1
    if ($selected) { return $selected.Path }
    throw "Unity $family.x was not found. Install it with Windows Build Support (Mono) in Unity Hub. For a custom install, run Build-Windows.cmd -UnityPath `"D:\Unity\6000.7.0b2\Editor\Unity.exe`" or set UNITY_HUB_EDITOR_ROOT to your Hub Editor folder."
}

function Initialize-ArenaEditorProject {
    param([string]$ProjectRoot,[string]$EditorPath)
    $version=Get-ArenaEditorVersion $EditorPath
    $versionPath=Join-Path $ProjectRoot 'ProjectSettings/ProjectVersion.txt'
    $manifestPath=Join-Path $ProjectRoot 'Packages/manifest.json'
    $originalVersion=Get-Content -LiteralPath $versionPath -Raw
    $originalManifest=Get-Content -LiteralPath $manifestPath -Raw
    $manifest=$originalManifest | ConvertFrom-Json
    $bundledRoot=Join-Path (Split-Path -Parent $EditorPath) 'Data/Resources/PackageManager/BuiltInPackages'
    $changes=@()
    foreach ($dependency in $manifest.dependencies.PSObject.Properties) {
        $packagePath=Join-Path $bundledRoot ($dependency.Name + '/package.json')
        if (-not (Test-Path -LiteralPath $packagePath -PathType Leaf)) { continue }
        $package=Get-Content -LiteralPath $packagePath -Raw | ConvertFrom-Json
        if ($package.name -ne $dependency.Name -or -not $package.version) { throw "Invalid bundled package manifest: $packagePath" }
        if ($dependency.Value -ne $package.version) {
            $changes += "$($dependency.Name): $($dependency.Value) -> $($package.version)"
            $dependency.Value=[string]$package.version
        }
    }
    $versionChanged=$originalVersion -notmatch ('(?m)^m_EditorVersion:\s*' + [regex]::Escape($version) + '\s*$')
    if ($versionChanged -or $changes.Count) {
        $backup=Join-Path $ProjectRoot ('Logs/editor-upgrade/' + (Get-Date -Format 'yyyyMMdd-HHmmss-ffff'))
        New-Item -ItemType Directory -Force -Path $backup | Out-Null
        Copy-Item -LiteralPath $versionPath -Destination (Join-Path $backup 'ProjectVersion.txt')
        Copy-Item -LiteralPath $manifestPath -Destination (Join-Path $backup 'manifest.json')
        $utf8=New-Object System.Text.UTF8Encoding($false)
        if ($changes.Count) { [IO.File]::WriteAllText($manifestPath,($manifest | ConvertTo-Json -Depth 50) + [Environment]::NewLine,$utf8) }
        if ($versionChanged) { [IO.File]::WriteAllText($versionPath,"m_EditorVersion: $version" + [Environment]::NewLine,$utf8) }
    }
    return [pscustomobject]@{Version=$version;Editor=$EditorPath;PackageChanges=$changes}
}
