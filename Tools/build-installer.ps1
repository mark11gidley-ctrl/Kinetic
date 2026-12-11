[CmdletBinding()]
param([string]$PlayerFolder,[switch]$SkipPlayerBuild,[switch]$TestPackage,[string]$UnityPath,[string]$EditorRoot,[ValidateSet("6000.6","6000.7")][string]$EditorFamily)
$ErrorActionPreference='Stop'
$project=Split-Path -Parent $PSScriptRoot
if(-not $PlayerFolder){$PlayerFolder=Join-Path $project 'Builds/Windows'}
if(-not $SkipPlayerBuild){
    $buildArgs=@{}
    if($UnityPath){$buildArgs.UnityPath=$UnityPath}
    if($EditorRoot){$buildArgs.EditorRoot=$EditorRoot}
    if($EditorFamily){$buildArgs.EditorFamily=$EditorFamily}
    & (Join-Path $PSScriptRoot 'build-final.ps1') @buildArgs
    if($LASTEXITCODE -ne 0){throw 'The game build failed; no installer was made.'}
}
$player=(Resolve-Path -LiteralPath $PlayerFolder).Path
foreach($required in @('ParkourTagArena.exe','UnityPlayer.dll','ParkourTagArena_Data/globalgamemanagers','ParkourTagArena_Data/Managed/ParkourTag.Arena.dll')){
    if(-not (Test-Path -LiteralPath (Join-Path $player $required) -PathType Leaf)){throw "Missing player file: $required. Build the game first."}
}
if(-not $TestPackage){
    $signature=[IO.File]::ReadAllBytes((Join-Path $player 'ParkourTagArena.exe'))
    if($signature.Length -lt 256 -or $signature[0] -ne 77 -or $signature[1] -ne 90){throw 'The player is not a Windows executable.'}
}
$compiler=Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
if(-not (Test-Path -LiteralPath $compiler)){throw 'The Windows .NET Framework compiler is unavailable.'}
$release=Join-Path $project 'Releases'
$work=Join-Path $project ('Logs/installer/package-'+(Get-Date -Format yyyyMMdd-HHmmss-ffff))
New-Item -ItemType Directory -Force $release,$work | Out-Null
$staging=Join-Path $work 'payload'
New-Item -ItemType Directory $staging | Out-Null
foreach($entry in Get-ChildItem -LiteralPath $player -Force){
    if($entry.Name -match 'BackUpThisFolder_ButDontShipItWithYourGame|BurstDebugInformation_DoNotShip'){continue}
    if($entry.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Player folder contains a directory link.'}
    if($entry.PSIsContainer -and (Get-ChildItem -LiteralPath $entry.FullName -Recurse -Force | Where-Object { $_.Attributes -band [IO.FileAttributes]::ReparsePoint })){throw 'Player folder contains a nested directory link.'}
    Copy-Item -LiteralPath $entry.FullName -Destination $staging -Recurse
}
$source=Join-Path $PSScriptRoot 'Installer/Setup.cs'
$info=Join-Path $work 'PackageInfo.cs'
'internal static class PackageInfo { public const string Hash = ""; }' | Set-Content -LiteralPath $info -Encoding UTF8
$references=@('/r:System.Windows.Forms.dll','/r:System.Drawing.dll','/r:System.Xml.Linq.dll','/r:System.IO.Compression.dll','/r:System.IO.Compression.FileSystem.dll','/r:Microsoft.CSharp.dll')
$uninstaller=Join-Path $staging 'Uninstall.exe'
& $compiler /nologo /target:winexe /platform:x64 /optimize+ /define:UNINSTALL "/out:$uninstaller" @references $source $info
if($LASTEXITCODE -ne 0){throw 'Uninstaller compilation failed.'}
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip=Join-Path $work 'payload.zip'
[IO.Compression.ZipFile]::CreateFromDirectory($staging,$zip,[IO.Compression.CompressionLevel]::Optimal,$false)
$hash=(Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
('internal static class PackageInfo { public const string Hash = "'+$hash+'"; }') | Set-Content -LiteralPath $info -Encoding UTF8
$name=if($TestPackage){'Kinetic-INSTALLER-TEST-ONLY.exe'}else{'Kinetic-1.1.0-Windows-Setup.exe'}
$setup=Join-Path $release $name
& $compiler /nologo /target:winexe /platform:x64 /optimize+ "/out:$setup" "/resource:$zip,payload.zip" @references $source $info
if($LASTEXITCODE -ne 0){throw 'Installer compilation failed.'}
[ordered]@{setup=$setup;sha256=(Get-FileHash -LiteralPath $setup -Algorithm SHA256).Hash;payloadSHA256=$hash;testOnly=[bool]$TestPackage;player=$player;created=(Get-Date).ToString('o')} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $work 'receipt.json') -Encoding UTF8
Write-Host "Created: $setup"
