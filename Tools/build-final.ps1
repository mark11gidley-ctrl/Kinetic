[CmdletBinding()]
param([string]$UnityPath,[string]$EditorRoot,[ValidateSet("6000.6","6000.7")][string]$EditorFamily,[switch]$DisableBurst,[ValidateRange(1,120)][int]$TimeoutMinutes=20)
$ErrorActionPreference='Stop'
$projectRoot=Split-Path -Parent $PSScriptRoot
$started=Get-Date
try {
    $arguments=@{Command='build';TimeoutMinutes=$TimeoutMinutes;DisableBurst=$DisableBurst}
    if($UnityPath){$arguments.UnityPath=$UnityPath}
    if($EditorRoot){$arguments.EditorRoot=$EditorRoot}
    if($EditorFamily){$arguments.EditorFamily=$EditorFamily}
    & (Join-Path $PSScriptRoot 'unity-agent.ps1') @arguments
    if($LASTEXITCODE -ne 0){throw 'Unity build failed. Inspect Logs/agent and confirm the editor opens normally in Unity Hub.'}
    $gameRoot=Join-Path $projectRoot 'Builds/Windows'
    $executable=Join-Path $gameRoot 'ParkourTagArena.exe'
    foreach($relative in @('ParkourTagArena.exe','UnityPlayer.dll','ParkourTagArena_Data/globalgamemanagers','ParkourTagArena_Data/Managed/ParkourTag.Arena.dll')){
        $item=Join-Path $gameRoot $relative
        if(-not (Test-Path -LiteralPath $item -PathType Leaf)){throw "Required Windows player output is missing: $relative"}
    }
    $buildLog=Get-ChildItem -LiteralPath (Join-Path $projectRoot 'Logs/agent') -Filter 'build-*.log' | Where-Object LastWriteTime -ge $started | Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if(-not $buildLog -or -not (Select-String -LiteralPath $buildLog.FullName -SimpleMatch '[Arena] Windows build succeeded' -Quiet)){throw 'This run has no successful Unity player-build completion marker.'}
    $binary=[System.IO.File]::ReadAllBytes($executable)
    if($binary.Length -lt 256 -or $binary[0] -ne 77 -or $binary[1] -ne 90){throw 'Windows executable signature is invalid.'}
    $releaseRoot=Join-Path $projectRoot 'Releases'
    New-Item -ItemType Directory -Force -Path $releaseRoot | Out-Null
    $archive=Join-Path $releaseRoot 'ParkourTagArena-v1.1.0-Kinetic-Windows.zip'
    Compress-Archive -Path (Join-Path $gameRoot '*') -DestinationPath $archive -Force
    $digest=(Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash
    [ordered]@{status='built';exe=$executable;archive=$archive;sha256=$digest}|ConvertTo-Json | Set-Content -LiteralPath (Join-Path $releaseRoot 'windows-build-receipt.json') -Encoding UTF8
    Write-Host "Verified player files and packaged: $archive"
    Write-Host 'Launch the complete Windows folder and perform the acceptance checks before distribution.'
}catch{Write-Error $_;exit 1}
