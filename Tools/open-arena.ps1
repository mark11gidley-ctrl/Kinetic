$ErrorActionPreference = 'Stop'
$arenaProject = Split-Path -Parent $PSScriptRoot
$version = (Select-String -LiteralPath (Join-Path $arenaProject 'ProjectSettings\ProjectVersion.txt') -Pattern '^m_EditorVersion: (.+)$').Matches[0].Groups[1].Value.Trim()
$editorExe = Join-Path 'C:\Program Files\Unity\Hub\Editor' ($version + '\Editor\Unity.exe')
if (-not (Test-Path -LiteralPath $editorExe)) { throw "Install Unity $version through Unity Hub, then open this folder as a project." }
# The editor owns importing, compiling and opening the prepared arena scene.
Start-Process -FilePath $editorExe -ArgumentList @('-projectPath', ('"' + $arenaProject + '"'), '-openfile', ('"' + (Join-Path $arenaProject 'Assets\_Project\Scenes\TagArena.unity') + '"')) -WindowStyle Hidden
