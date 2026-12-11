$ErrorActionPreference='Stop'
$project=Split-Path -Parent $PSScriptRoot
$session=Get-Content -LiteralPath (Join-Path $project 'Logs/installer/test-session.json') -Raw | ConvertFrom-Json
$testRoot=[IO.Path]::GetFullPath($session.root)
if(-not $testRoot.StartsWith([IO.Path]::GetFullPath([IO.Path]::GetTempPath()),[StringComparison]::OrdinalIgnoreCase) -or (Split-Path -Leaf $testRoot) -notlike 'Kinetic-Installer-QA-*'){throw 'Unexpected test location.'}
$retained=Join-Path $testRoot 'player-created-keep.txt'
'Sample player file that uninstall must retain.' | Set-Content -LiteralPath $retained
$uninstaller=Join-Path $testRoot 'Uninstall.exe'
$process=Start-Process -FilePath $uninstaller -ArgumentList @('/quiet','/test-root',('"'+$testRoot+'"')) -WindowStyle Hidden -PassThru -Wait
if($process.ExitCode -ne 0){throw 'Uninstaller launcher failed.'}
$deadline=(Get-Date).AddSeconds(30)
while((Test-Path -LiteralPath $uninstaller) -and (Get-Date) -lt $deadline){Start-Sleep -Milliseconds 250}
if((Test-Path -LiteralPath $uninstaller) -or (Test-Path -LiteralPath (Join-Path $testRoot 'ParkourTagArena.exe'))){throw 'Installed executables were not removed.'}
if(Test-Path -LiteralPath 'HKCU:/Software/Microsoft/Windows/CurrentVersion/Uninstall/Kinetic-7B1F82EF-Test'){throw 'Uninstall registration remains.'}
foreach($shortcut in @((Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) 'Kinetic Installer Test.lnk'),(Join-Path ([Environment]::GetFolderPath('Programs')) 'Kinetic Installer Test'))){if(Test-Path -LiteralPath $shortcut){throw "Shortcut remains: $shortcut"}}
if(-not (Test-Path -LiteralPath $retained)){throw 'Player-created file was removed.'}
$remaining=@(Get-ChildItem -LiteralPath $testRoot -Recurse -File)
if($remaining.Count -ne 1 -or $remaining[0].FullName -ne $retained){throw 'Unexpected files remain after uninstall.'}
$session | Add-Member -NotePropertyName uninstall -NotePropertyValue 'passed; player-created file preserved' -Force
$session | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $project 'Logs/installer/test-session.json') -Encoding UTF8
Write-Host 'UNINSTALL PASS: game files, shortcuts and registration removed; player-created file preserved.'
