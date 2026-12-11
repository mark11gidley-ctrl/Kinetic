[CmdletBinding()]
param([string]$UnityPath,[string]$EditorRoot,[ValidateSet("6000.6","6000.7")][string]$EditorFamily,[switch]$DisableBurst)
$ErrorActionPreference = 'Stop'
$arenaProject = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'unity-editor.ps1')
try {
    $editorExe = Resolve-ArenaEditor -ProjectRoot $arenaProject -UnityPath $UnityPath -EditorRoot $EditorRoot -EditorFamily $EditorFamily
    $lock = Join-Path $arenaProject 'Temp/UnityLockfile'
    if (Test-Path -LiteralPath $lock) {
        try { $stream=[IO.File]::Open($lock,'Open','ReadWrite','None');$stream.Dispose() }
        catch { throw 'This project is already open. Use its existing Unity window or close it before reopening.' }
    }
    $prepared = Initialize-ArenaEditorProject -ProjectRoot $arenaProject -EditorPath $editorExe
    Write-Host "Opening Unity $($prepared.Version)"
    foreach ($change in $prepared.PackageChanges) { Write-Host $change }
    $arguments=@('-projectPath',('"' + $arenaProject + '"'))
    if ($DisableBurst) { $arguments+='--burst-disable-compilation' }
    Start-Process -FilePath $editorExe -ArgumentList $arguments
} catch { Write-Host $_.Exception.Message -ForegroundColor Red;exit 1 }
