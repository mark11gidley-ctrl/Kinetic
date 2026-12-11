$ErrorActionPreference='Stop'
$project=Split-Path -Parent $PSScriptRoot
$setup=Join-Path $project 'Releases/Kinetic-1.1.0-Windows-Setup.exe'
$testRoot=Join-Path ([IO.Path]::GetTempPath()) ('Kinetic-Installer-QA-'+[Guid]::NewGuid().ToString('N'))
$testKey='HKCU:/Software/Microsoft/Windows/CurrentVersion/Uninstall/Kinetic-7B1F82EF-Test'
if(Test-Path -LiteralPath $testKey){throw 'An earlier test registration exists; refusing to replace it.'}
$desktop=Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) 'Kinetic Installer Test.lnk'
$menu=Join-Path ([Environment]::GetFolderPath('Programs')) 'Kinetic Installer Test'
if((Test-Path -LiteralPath $desktop) -or (Test-Path -LiteralPath $menu)){throw 'Earlier test shortcuts exist; refusing to replace them.'}
$process=Start-Process -FilePath $setup -ArgumentList @('/quiet','/test-root',('"'+$testRoot+'"')) -WindowStyle Hidden -PassThru -Wait
if($process.ExitCode -ne 0){throw "Install failed: $($process.ExitCode). See TEMP/Kinetic-Setup-error.log"}
[xml]$receipt=Get-Content -LiteralPath (Join-Path $testRoot 'install-receipt.xml') -Raw
foreach($row in $receipt.install.file){$file=Join-Path $testRoot $row.path;if((Get-FileHash -LiteralPath $file).Hash.ToLowerInvariant() -ne $row.sha256){throw "Installed file differs: $($row.path)"}}
if(-not (Test-Path -LiteralPath $testKey)){throw 'Apps uninstall entry missing.'}
foreach($shortcut in @($desktop,(Join-Path $menu 'Kinetic.lnk'),(Join-Path $menu 'Uninstall Kinetic.lnk'))){if(-not (Test-Path -LiteralPath $shortcut)){throw "Shortcut missing: $shortcut"}}
$second=Start-Process -FilePath $setup -ArgumentList @('/quiet','/test-root',('"'+$testRoot+'"')) -WindowStyle Hidden -PassThru -Wait
if($second.ExitCode -eq 0){throw 'Installer overwrote an existing install.'}
$evidence=Join-Path $project 'Logs/installer/test-session.json'
[ordered]@{root=$testRoot;files=@($receipt.install.file).Count;install='passed';hashes='passed';shortcuts='passed';uninstallEntry='passed';existingInstallRefused='passed';setup=$setup} | ConvertTo-Json | Set-Content -LiteralPath $evidence -Encoding UTF8
Write-Host "INSTALL PASS: $testRoot"
Write-Host 'Run the installed game, then complete uninstall validation with Tools/test-uninstall.ps1.'
