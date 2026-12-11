<#
.SYNOPSIS
    Agent-facing wrapper around Unity batch mode for this project. Prints exactly one JSON object.

.DESCRIPTION
    Commands:
      compile  Open the project headless, compile all assemblies, quit.
      setup    Compile, then run ParkourTag.Editor.ParkourProjectSetup.RunFullSetup.
      test     Run EditMode and/or PlayMode tests (-Platform, optional -TestFilter regex).
      parse    Analyse an existing Unity log (-LogPath) without launching Unity.

    Output contract (stdout, JSON):
      status         success | warning | error
      summary        one line
      errors         [{ kind, detail, root_cause_hint, retry, stop_when }]
      compile_errors [{ file, line, code, message, hint }]
      tests          { EditMode/PlayMode: { total, passed, failed, failures[] } }
      warnings       [string]
      next_actions   [string]
      artifacts      { logs[], results[], ledger }
    Exit code: 0 for success/warning, 1 for error.

.EXAMPLE
    powershell -NoProfile -File Tools/unity-agent.ps1 -Command test -Platform EditMode
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidateSet('compile', 'setup', 'test', 'parse', 'arena-setup', 'build')]
    [string]$Command,

    [ValidateSet('EditMode', 'PlayMode', 'All')]
    [string]$Platform = 'All',

    [string]$TestFilter,
    [string]$LogPath,
    [ValidateRange(1, 120)]
    [int]$TimeoutMinutes = 20,
    [string]$UnityPath,
    [string]$EditorRoot,
    [ValidateSet("6000.6","6000.7")][string]$EditorFamily,
    [switch]$DisableBurst
)

$ErrorActionPreference = 'Stop'
$ProjectPath = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'unity-editor.ps1')
$AgentLogDir = Join-Path $ProjectPath 'Logs\agent'
$LedgerPath = Join-Path $AgentLogDir 'runs.jsonl'
$ManifestPath = Join-Path $ProjectPath 'Packages\manifest.json'
$SetupMethod = 'ParkourTag.Editor.ParkourProjectSetup.RunFullSetup'
$SetupDoneMarker = '[ParkourTag] Setup complete'
$ProjectCodePrefix = 'Assets\_Project'
$Stopwatch = [System.Diagnostics.Stopwatch]::StartNew()

# ---------------------------------------------------------------- knowledge

# Hints only for codes whose cause in this project is known; anything else gets the generic hint.
$CompileHints = @{
    'CS0619' = 'API is obsolete-as-error in this Unity version. GetInstanceID: key collections by the UnityEngine.Object itself or use GetEntityId().'
    'CS0246' = 'Type or namespace not found: add the owning assembly to this asmdef''s "references" and check using directives.'
    'CS0234' = 'Namespace member not found: the package may be missing from Packages/manifest.json or the asmdef reference is wrong.'
}
$GenericCompileHint = 'Open the file at the reported line; fix, then rerun -Command compile.'

# Fatal log signatures -> recovery contract.
$FatalSignatures = @(
    @{
        kind            = 'project_locked'
        pattern         = 'another Unity instance is running|Multiple Unity instances cannot open the same project'
        root_cause_hint = 'The Unity editor GUI (or another batch run) has this project open.'
        retry           = 'Ask the user to close the editor on this project, then rerun the same command.'
        stop_when       = 'Immediately. Never kill the user''s editor process.'
    },
    @{
        kind            = 'license'
        pattern         = 'No valid Unity Editor license|License is not active|licen[cs]e.*(error|invalid|expired)|Connection to channel LicenseClient-.*refused|com\.unity\.editor\.headless.*was not found'
        root_cause_hint = 'The editor cannot use its licensing service. This can be a license or local IPC/service startup issue.'
        retry           = 'Open Unity Hub and confirm the editor and its licensing service can start normally before rerunning.'
        stop_when       = 'Immediately; this needs the user.'
    },
    @{
        kind            = 'package_resolution'
        pattern         = 'An error occurred while resolving packages|Cannot perform upm operation'
        root_cause_hint = 'A Packages/manifest.json entry is invalid for this editor, or the registry is unreachable.'
        retry           = 'Check the version against <Editor>\Data\Resources\PackageManager\Editor\manifest.json, fix, rerun once.'
        stop_when       = 'Same package error twice in a row.'
    },
    @{
        kind            = 'burst_service'
        pattern         = 'Deferred Burst compiler server command failed|unity-burst-.*Process output:'
        root_cause_hint = 'The Burst compiler service failed to start or connect.'
        retry           = 'Resolve the local Burst service startup failure, then rerun the same command.'
        stop_when       = 'Service still unavailable: report the log and do not claim a successful Unity build.'
    }
)

# ---------------------------------------------------------------- helpers

function New-Result {
    [ordered]@{
        status           = 'success'
        command          = $Command
        summary          = ''
        errors           = New-Object System.Collections.Generic.List[object]
        compile_errors   = New-Object System.Collections.Generic.List[object]
        tests            = [ordered]@{}
        warnings         = New-Object System.Collections.Generic.List[string]
        next_actions     = New-Object System.Collections.Generic.List[string]
        artifacts        = [ordered]@{
            logs    = New-Object System.Collections.Generic.List[string]
            results = New-Object System.Collections.Generic.List[string]
            ledger  = $LedgerPath
        }
        duration_seconds = 0
    }
}

function Add-Error($Result, [string]$Kind, [string]$Detail, [string]$Hint, [string]$Retry, [string]$StopWhen) {
    $Result.status = 'error'
    $Result.errors.Add([ordered]@{ kind = $Kind; detail = $Detail; root_cause_hint = $Hint; retry = $Retry; stop_when = $StopWhen })
}

function Resolve-UnityExe {
    $editor = Resolve-ArenaEditor -ProjectRoot $ProjectPath -UnityPath $UnityPath -EditorRoot $EditorRoot -EditorFamily $EditorFamily
    $prepared = Initialize-ArenaEditorProject -ProjectRoot $ProjectPath -EditorPath $editor
    return $editor
}

function Test-ProjectLocked {
    $lockFile = Join-Path $ProjectPath 'Temp\UnityLockfile'
    if (-not (Test-Path $lockFile)) { return $false }
    try {
        $stream = [System.IO.File]::Open($lockFile, 'Open', 'ReadWrite', 'None')
        $stream.Close()
        return $false
    } catch {
        return $true
    }
}

function Get-ManifestPackages {
    if (-not (Test-Path $ManifestPath)) { return @() }
    $json = Get-Content -Raw $ManifestPath | ConvertFrom-Json
    return @($json.dependencies.PSObject.Properties.Name)
}

function Format-Argument([string]$Value) {
    if ($Value -match '\s') { return '"' + $Value + '"' }
    return $Value
}

function Invoke-Unity([string[]]$Arguments) {
    $exe = Resolve-UnityExe
      if ($Command -eq 'build') {
          $support = Join-Path (Split-Path -Parent $exe) 'Data/PlaybackEngines/windowsstandalonesupport'
          if (-not (Test-Path -LiteralPath $support -PathType Container)) { throw 'Windows Build Support is missing for the selected Unity editor. Add Windows Build Support (Mono) through Unity Hub.' }
      }
    if ($DisableBurst) { $Arguments += '--burst-disable-compilation' }
    $quoted = $Arguments | ForEach-Object { Format-Argument $_ }
    $process = Start-Process -FilePath $exe -ArgumentList $quoted -PassThru -WindowStyle Hidden
    $null = $process.Handle  # cache the handle so ExitCode is readable after exit
    if (-not $process.WaitForExit($TimeoutMinutes * 60 * 1000)) {
        try { $process.Kill() } catch { }
        return @{ ExitCode = $null; TimedOut = $true }
    }
    return @{ ExitCode = $process.ExitCode; TimedOut = $false }
}

function New-LogPath([string]$Name) {
    $stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
    return Join-Path $AgentLogDir "$Name-$stamp.log"
}

# Reads a Unity log and records fatal signatures, compile errors and project warnings.
function Read-UnityLog($Result, [string]$Path) {
    if (-not (Test-Path $Path)) {
        Add-Error $Result 'missing_log' "No log at $Path" 'Unity exited before writing a log (bad path, or crashed at launch).' 'Check -UnityPath / UNITY_EXE, then rerun once.' 'Log still missing after one retry.'
        return
    }
    $text = Get-Content -Raw $Path

    foreach ($sig in $FatalSignatures) {
        if ($text -match $sig.pattern) {
            Add-Error $Result $sig.kind $Matches[0] $sig.root_cause_hint $sig.retry $sig.stop_when
        }
    }

    $seen = @{}
    foreach ($m in [regex]::Matches($text, '(?m)^(?<file>[^\r\n(]+)\((?<line>\d+),\d+\): error (?<code>CS\d+): (?<msg>[^\r\n]+)')) {
        $key = $m.Value.Trim()
        if ($seen.ContainsKey($key)) { continue }
        $seen[$key] = $true
        $code = $m.Groups['code'].Value
        $hint = $GenericCompileHint
        if ($CompileHints.ContainsKey($code)) { $hint = $CompileHints[$code] }
        $Result.compile_errors.Add([ordered]@{
            file    = $m.Groups['file'].Value.Trim()
            line    = [int]$m.Groups['line'].Value
            code    = $code
            message = $m.Groups['msg'].Value.Trim()
            hint    = $hint
        })
    }
    if ($Result.compile_errors.Count -gt 0) {
        Add-Error $Result 'compile' "$($Result.compile_errors.Count) compiler error(s)" 'See compile_errors[].hint.' 'Fix every listed error, then rerun -Command compile.' 'The same error set appears after two fix attempts: report to the user.'
    }

    $warningSeen = @{}
    foreach ($m in [regex]::Matches($text, '(?m)^[^\r\n]*warning CS\d+:[^\r\n]*')) {
        $w = $m.Value.Trim()
        if ($w.StartsWith($ProjectCodePrefix) -and -not $warningSeen.ContainsKey($w)) {
            $warningSeen[$w] = $true
            $Result.warnings.Add("compiler: $w")
        }
    }
}

function Read-TestResults($Result, [string]$TestPlatform, [string]$Path) {
    if (-not (Test-Path $Path)) {
        if ($Result.errors.Count -eq 0) {
            Add-Error $Result 'missing_test_results' "$TestPlatform produced no results file" 'The test run aborted before writing results (crash, or a test assembly failed to load).' 'Read the log in artifacts.logs; rerun once.' 'Results still missing after one retry.'
        }
        return
    }
    $Result.artifacts.results.Add($Path)
    [xml]$xml = Get-Content -Raw $Path
    $run = $xml.'test-run'
    $failures = New-Object System.Collections.Generic.List[object]
    foreach ($case in $xml.SelectNodes("//test-case[@result='Failed']")) {
        $location = ''
        $stack = $case.SelectSingleNode('failure/stack-trace')
        if ($stack -and $stack.InnerText -match 'in (?<path>[^\r\n]+\.cs):(?<line>\d+)') {
            $location = "$($Matches['path']):$($Matches['line'])"
        }
        $message = ''
        $messageNode = $case.SelectSingleNode('failure/message')
        if ($messageNode) { $message = ($messageNode.InnerText -replace '\s+', ' ').Trim() }
        $failures.Add([ordered]@{ name = $case.name; message = $message; location = $location })
    }
    $Result.tests[$TestPlatform] = [ordered]@{
        total    = [int]$run.total
        passed   = [int]$run.passed
        failed   = [int]$run.failed
        failures = $failures
    }
    if ([int]$run.failed -gt 0) {
        Add-Error $Result 'tests_failed' "${TestPlatform}: $($run.failed) failed" 'Decide per failure whether the test or the code is wrong; check the test''s own setup first (both M1 failures were test bugs).' "Fix, then rerun -Command test -Platform $TestPlatform -TestFilter <name>." 'A failure survives two fixes: report it to the user with its message and location.'
    }
}

function Write-Ledger($Result) {
    $failed = 0
    foreach ($key in $Result.tests.Keys) { $failed += $Result.tests[$key].failed }
    $entry = [ordered]@{
        timestamp        = (Get-Date).ToString('o')
        command          = $Command
        platform         = $Platform
        filter           = $TestFilter
        status           = $Result.status
        duration_seconds = $Result.duration_seconds
        compile_errors   = $Result.compile_errors.Count
        tests_failed     = $failed
        error_kinds      = @($Result.errors | ForEach-Object { $_.kind })
    }
    Add-Content -Path $LedgerPath -Value ($entry | ConvertTo-Json -Compress -Depth 4) -Encoding UTF8
}

function Test-StopTesting($Result) {
    if ($Result.compile_errors.Count -gt 0) { return $true }
    foreach ($e in $Result.errors) {
        if ($e.kind -in @('project_locked', 'license', 'package_resolution', 'timeout')) { return $true }
    }
    return $false
}

# ---------------------------------------------------------------- run

$result = New-Result
New-Item -ItemType Directory -Force -Path $AgentLogDir | Out-Null

if ($Command -eq 'parse') {
    if (-not $LogPath) {
        Add-Error $result 'bad_arguments' '-LogPath is required for parse' 'Missing argument.' 'Rerun with -LogPath <unity log>.' 'N/A'
    } else {
        $result.artifacts.logs.Add($LogPath)
        Read-UnityLog $result $LogPath
    }
} elseif (Test-ProjectLocked) {
    $sig = $FatalSignatures[0]
    Add-Error $result $sig.kind 'Temp\UnityLockfile is held by another process' $sig.root_cause_hint $sig.retry $sig.stop_when
} else {
    $manifestBefore = Get-ManifestPackages
    $baseArgs = @('-batchmode', '-projectPath', $ProjectPath)

    if ($Command -in @('compile', 'setup', 'arena-setup', 'build')) {
        $log = New-LogPath $Command
        $unityArgs = $baseArgs + @('-nographics', '-quit', '-logFile', $log)
        if ($Command -eq 'setup') { $unityArgs += @('-executeMethod', $SetupMethod) }
        if ($Command -eq 'arena-setup') { $unityArgs += @('-executeMethod', 'ParkourTag.Arena.Editor.ArenaProjectBuilder.Setup') }
        if ($Command -eq 'build') { $unityArgs += @('-executeMethod', 'ParkourTag.Arena.Editor.ArenaProjectBuilder.BuildWindows') }
        $run = Invoke-Unity $unityArgs
        $result.artifacts.logs.Add($log)
        if ($run.TimedOut) {
            Add-Error $result 'timeout' "Unity did not exit within $TimeoutMinutes min" 'The first import of new packages can be slow; otherwise a modal dialog or a hang.' "Rerun once with -TimeoutMinutes $([Math]::Min(120, $TimeoutMinutes * 2))." 'Second timeout: report to the user with the log path.'
        }
        Read-UnityLog $result $log
        if ($Command -eq 'setup' -and $result.status -ne 'error' -and -not (Select-String -Path $log -SimpleMatch $SetupDoneMarker -Quiet)) {
            Add-Error $result 'setup_incomplete' "'$SetupDoneMarker' not found in log" 'RunFullSetup threw or logged an error before finishing (look for [ParkourTag] lines).' 'Fix the reported problem, then rerun -Command setup.' 'Same failure twice.'
        }
    } else {
        $platforms = @('EditMode', 'PlayMode')
        if ($Platform -ne 'All') { $platforms = @($Platform) }
        foreach ($testPlatform in $platforms) {
            $stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
            $log = Join-Path $AgentLogDir "test-$testPlatform-$stamp.log"
            $xmlPath = Join-Path $AgentLogDir "results-$testPlatform-$stamp.xml"
            $unityArgs = $baseArgs + @('-runTests', '-testPlatform', $testPlatform, '-testResults', $xmlPath, '-logFile', $log)
            if ($testPlatform -eq 'EditMode') { $unityArgs += '-nographics' }
            if ($TestFilter) { $unityArgs += @('-testFilter', $TestFilter) }
            $run = Invoke-Unity $unityArgs
            $result.artifacts.logs.Add($log)
            if ($run.TimedOut) {
                Add-Error $result 'timeout' "$testPlatform tests did not finish within $TimeoutMinutes min" 'A test may be waiting forever (a UnityTest with no exit condition).' 'Rerun with -TestFilter to isolate it, or raise -TimeoutMinutes.' 'Second timeout: report to the user.'
            }
            Read-UnityLog $result $log
            Read-TestResults $result $testPlatform $xmlPath
            if (Test-StopTesting $result) { break }
        }
    }

    # Unity can silently rewrite the manifest (it re-added deprecated default packages during M1).
    $manifestAfter = Get-ManifestPackages
    $added = @($manifestAfter | Where-Object { $manifestBefore -notcontains $_ })
    $removed = @($manifestBefore | Where-Object { $manifestAfter -notcontains $_ })
    if ($added.Count -gt 0) { $result.warnings.Add('manifest drift: Unity added ' + ($added -join ', ')) }
    if ($removed.Count -gt 0) { $result.warnings.Add('manifest drift: Unity removed ' + ($removed -join ', ')) }
}

if ($result.status -eq 'success' -and $result.warnings.Count -gt 0) { $result.status = 'warning' }

# ---------------------------------------------------------------- summary and next actions

$testParts = @()
foreach ($key in $result.tests.Keys) {
    $t = $result.tests[$key]
    $testParts += "$key $($t.passed)/$($t.total) passed"
}
$testSuffix = ''
if ($testParts.Count -gt 0) { $testSuffix = ' (' + ($testParts -join '; ') + ')' }

switch ($result.status) {
    'success' {
        $result.summary = "$Command succeeded$testSuffix"
        $result.next_actions.Add('Proceed with the task.')
    }
    'warning' {
        $result.summary = "$Command succeeded with $($result.warnings.Count) warning(s)$testSuffix"
        if ($result.warnings | Where-Object { $_ -like 'manifest drift*' }) {
            $result.next_actions.Add('Review Packages/manifest.json: remove packages Unity added that the project does not need, then rerun -Command compile.')
        }
        if ($result.warnings | Where-Object { $_ -like 'compiler:*' }) {
            $result.next_actions.Add('Fix the project compiler warnings (the project targets zero warnings).')
        }
    }
    'error' {
        $kinds = ($result.errors | ForEach-Object { $_.kind } | Select-Object -Unique) -join ', '
        $result.summary = "$Command failed: $kinds$testSuffix"
        foreach ($e in $result.errors) { $result.next_actions.Add("[$($e.kind)] $($e.retry) Stop when: $($e.stop_when)") }
    }
}

$Stopwatch.Stop()
$result.duration_seconds = [Math]::Round($Stopwatch.Elapsed.TotalSeconds, 1)
Write-Ledger $result
$result | ConvertTo-Json -Depth 8
if ($result.status -eq 'error') { exit 1 }
exit 0
