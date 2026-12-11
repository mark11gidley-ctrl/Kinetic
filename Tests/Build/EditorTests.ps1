$ErrorActionPreference='Stop'
$project=Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
. (Join-Path $project 'Tools/unity-editor.ps1')
$fixture=Join-Path ([IO.Path]::GetTempPath()) ('kinetic-editor-tests-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $fixture | Out-Null
$count=0
function Check([bool]$condition,[string]$label) { if(-not $condition){throw "FAIL: $label"};$script:count++ }
$fakeProject=Join-Path $fixture 'project with spaces'
foreach($dir in @('Tools','Packages','ProjectSettings')) { New-Item -ItemType Directory -Path (Join-Path $fakeProject $dir) -Force | Out-Null }
Copy-Item -LiteralPath (Join-Path $project 'Tools/editor-compatibility.json') -Destination (Join-Path $fakeProject 'Tools/editor-compatibility.json')
Set-Content -LiteralPath (Join-Path $fakeProject 'Tools/editor-compatibility.json') -Value '{"preferredEditorFamily":"6000.7"}'
Set-Content -LiteralPath (Join-Path $fakeProject 'ProjectSettings/ProjectVersion.txt') -Value 'm_EditorVersion: 6000.6.6f1'
Set-Content -LiteralPath (Join-Path $fakeProject 'Packages/manifest.json') -Value '{"dependencies":{"com.unity.render-pipelines.universal":"17.6.0","com.unity.ai.navigation":"2.0.15"}}'
$editors=Join-Path $fixture 'custom editors'
foreach($version in @('6000.6.6f1','6000.7.0b2','6000.7.0b12','6000.7.1f1')) {
    $dir=Join-Path $editors ($version + '/Editor');New-Item -ItemType Directory -Path $dir -Force | Out-Null
    # Path fixtures only. These are never launched and contain no executable code.
    New-Item -ItemType File -Path (Join-Path $dir 'Unity.exe') | Out-Null
}
$priorExe=$env:UNITY_EXE;$priorRoot=$env:UNITY_HUB_EDITOR_ROOT
try {
    $env:UNITY_EXE=$null;$env:UNITY_HUB_EDITOR_ROOT=$null
    $selected=Resolve-ArenaEditor -ProjectRoot $fakeProject -EditorRoot $editors
    Check ($selected.EndsWith('6000.7.1f1\Editor\Unity.exe')) 'find latest matching family under custom root'
    $beta=Join-Path $editors '6000.7.0b12/Editor/Unity.exe'
    Check ((Resolve-ArenaEditor -ProjectRoot $fakeProject -UnityPath $beta) -eq $beta) 'explicit path supports spaces and beta builds'
    $env:UNITY_EXE=$beta
    Check ((Resolve-ArenaEditor -ProjectRoot $fakeProject -EditorRoot $editors) -eq $beta) 'environment executable override'
    $env:UNITY_EXE=$null;$env:UNITY_HUB_EDITOR_ROOT=$editors
    Check ((Resolve-ArenaEditor -ProjectRoot $fakeProject) -eq $selected) 'environment Hub root override'
    $bad=$false;try {Resolve-ArenaEditor -ProjectRoot $fakeProject -UnityPath (Join-Path $editors '6000.6.6f1/Editor/Unity.exe') | Out-Null}catch{$bad=$_.Exception.Message -like '*targets Unity 6000.7*'}
    Check $bad 'reject wrong editor family'
    Check ((Resolve-ArenaEditor -ProjectRoot $fakeProject -EditorRoot $editors -EditorFamily '6000.6').EndsWith('6000.6.6f1\Editor\Unity.exe')) 'explicit legacy editor family remains available'
    Check ((Resolve-ArenaEditor -ProjectRoot $fakeProject -EditorRoot $editors -EditorFamily '6000.7') -eq $selected) 'dedicated 6000.7 launcher selects 6000.7'
    $bad=$false;try {Resolve-ArenaEditor -ProjectRoot $fakeProject -UnityPath (Join-Path $fixture 'absent.exe') | Out-Null}catch{$bad=$_.Exception.Message -like '*not found*'}
    Check $bad 'clear error for absent explicit executable'
    $packageRoot=Join-Path (Split-Path -Parent $selected) 'Data/Resources/PackageManager/BuiltInPackages/com.unity.render-pipelines.universal'
    New-Item -ItemType Directory -Path $packageRoot -Force | Out-Null
    Set-Content -LiteralPath (Join-Path $packageRoot 'package.json') -Value '{"name":"com.unity.render-pipelines.universal","version":"17.7.0"}'
    $result=Initialize-ArenaEditorProject -ProjectRoot $fakeProject -EditorPath $selected
    Check ($result.Version -eq '6000.7.1f1') 'upgrade selects actual installed version'
    Check ($result.PackageChanges.Count -eq 1) 'only changed bundled dependency is reported'
    $manifest=Get-Content -LiteralPath (Join-Path $fakeProject 'Packages/manifest.json') -Raw | ConvertFrom-Json
    Check ($manifest.dependencies.'com.unity.render-pipelines.universal' -eq '17.7.0') 'bundled package version synchronized'
    Check ($manifest.dependencies.'com.unity.ai.navigation' -eq '2.0.15') 'registry-only dependency preserved'
    $versionText=Get-Content -LiteralPath (Join-Path $fakeProject 'ProjectSettings/ProjectVersion.txt') -Raw
    Check ($versionText.Trim() -eq 'm_EditorVersion: 6000.7.1f1') 'ProjectVersion matches selected patch without invented revision'
    Check (@(Get-ChildItem -LiteralPath (Join-Path $fakeProject 'Logs/editor-upgrade') -Recurse -Filter 'manifest.json').Count -eq 1) 'manifest backup retained'
    $again=Initialize-ArenaEditorProject -ProjectRoot $fakeProject -EditorPath $selected
    Check ($again.PackageChanges.Count -eq 0) 'second preparation is idempotent'
    Check (@(Get-ChildItem -LiteralPath (Join-Path $fakeProject 'Logs/editor-upgrade') -Directory).Count -eq 1) 'idempotent preparation creates no redundant backup'
    Write-Host "PASS: $count editor selection and package migration assertions. No Unity process launched."
} finally { $env:UNITY_EXE=$priorExe;$env:UNITY_HUB_EDITOR_ROOT=$priorRoot }
