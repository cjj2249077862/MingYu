# Test our zip from its own copy. Both storage and .NET lookup are isolated.
param([ValidatePattern('^\d+\.\d+\.\d+$')][string]$Version = '0.1.13')
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$archive = Join-Path $root "output/playtest/MingYu-$Version-Win64.zip"
$run = Join-Path $root ('output/runtime-check/portable-' + [guid]::NewGuid().ToString('N').Substring(0,12))
$dest = Join-Path $run 'New Folder'
New-Item -ItemType Directory -Path $dest -Force | Out-Null
Write-Output "Testing under $dest"
Expand-Archive -LiteralPath $archive -DestinationPath $dest
# The private .NET runtime also contains createdump.exe. Only the game
# executable lives at the top level next to the project pack.
$folders = @(Get-ChildItem -LiteralPath $dest -Directory)
if ($folders.Count -ne 1) { throw 'Expected one game folder' }
$players = @(Get-ChildItem -LiteralPath $folders[0].FullName -File -Filter '*.exe')
if ($players.Count -ne 1 -or $players[0].VersionInfo.ProductVersion -ne "$Version.0") {
    throw 'Expected a single Windows game executable for this version'
}
$player = $players[0]
$data = Join-Path $player.DirectoryName 'data_MingYu_windows_x86_64'
$trace = Join-Path $run 'host-trace.txt'

function Test-PlaytestRun([string]$Name, [string[]]$Options, [string[]]$Expected) {
    $log = Join-Path $run "$Name.log"
    $launch = @('--log-file', ('"' + $log + '"'), '--audio-driver','Dummy') + $Options
    $p = Start-Process -FilePath $player.FullName -WorkingDirectory $run -ArgumentList $launch -WindowStyle Hidden -PassThru
    if (!$p.WaitForExit(180000)) { throw "Test timed out. Inspect PID $($p.Id) and $log" }
    if ($p.ExitCode -ne 0 -or !(Test-Path -LiteralPath $log)) { throw "Game failed ($($p.ExitCode)). See $log" }
    $details = [IO.File]::ReadAllText($log)
    if ($details -match 'ERROR:|WARNING:|SCRIPT ERROR:|\bFAIL\b|Unhandled exception') { throw "See $log" }
    foreach ($marker in $Expected) {
        if (!$details.Contains($marker)) { throw "Did not find '$marker' in $log" }
    }
    Write-Output "$Name passed"
}

$vars = @{
    APPDATA = $run
    LOCALAPPDATA = $run
    DOTNET_ROOT = (Join-Path $run 'no-sdk')
    DOTNET_ROOT_X64 = (Join-Path $run 'no-sdk')
    DOTNET_MULTILEVEL_LOOKUP = '0'
    DOTNET_HOST_TRACE = '1'
    DOTNET_HOST_TRACEFILE = $trace
    Path = $env:SystemRoot + '\System32;' + $env:SystemRoot
}
$before = @{}
try {
    foreach ($key in $vars.Keys) {
        $before[$key] = [Environment]::GetEnvironmentVariable($key,'Process')
        [Environment]::SetEnvironmentVariable($key,$vars[$key],'Process')
    }
    $sevenRooms = [version]$Version -ge [version]'0.1.7'
    $lastRoute = if ($sevenRooms) { 7 } else { 3 }
    $checks = @('MINGYU checks failed: 0') + @(0..$lastRoute | ForEach-Object { "ROUTE $_ WIN" })
    Test-PlaytestRun 'checks' @('--headless','--quit-after','5','--','--qa-check') $checks
    $hostLog = [IO.File]::ReadAllText($trace)
    if (!$hostLog.Contains('Executing as a self-contained app') -or
        !$hostLog.Contains((Join-Path $data 'coreclr.dll'))) { throw 'Did not load the local runtime' }
    $env:DOTNET_HOST_TRACE = '0'
    $window = @('--windowed','--position','-6000,-5000','--resolution','1280x720')
    Test-PlaytestRun 'title' ($window + @('--quit-after','100')) @('Godot Engine','OpenGL')
    $tourChecks = @('CROWD PASS','PRACTICE PASS','GUARD PASS','COUNTER PASS normal','COUNTER PASS gold','COUNTER PASS break','TOUR PASS')
    if ($sevenRooms) {
        $tourChecks += @('FIELD PASS','NIGHT PASS','NIGHT CAMPAIGN PASS','UI Win room 7')
    } else {
        $tourChecks += 'UI Win room 5'
    }
    Test-PlaytestRun 'tour' ($window + @('--quit-after','4800','--','--qa-tour',('"' + $run + '"'))) $tourChecks
    Test-PlaytestRun 'combat' ($window + @('--fixed-fps','60','--quit-after','900','--','--qa-combat',('"' + $run + '"'))) @(
        'TAKE 3 frame=582 hits=21 kills=6 life=900','TAKE 4 frame=738 hits=12 kills=12 life=900','COMBAT TOUR PASS')
    if ([version]$Version -ge [version]'0.1.5') {
        $tour = [IO.File]::ReadAllText((Join-Path $run 'tour.log'))
        if (!$tour.Contains('ARTS PASS') -or !$tour.Contains('SCHOOLS PASS')) { throw 'Missing trial or mixed reward checks' }
        Test-PlaytestRun 'arts' ($window + @('--fixed-fps','60','--quit-after','1550','--','--qa-arts',('"' + $run + '"'))) @(
            'CLIP 0 Soul/1','CLIP 1 Soul/5','CLIP 2 Orbit/1','CLIP 3 Orbit/5',
            'CLIP 4 Mountain/1','CLIP 5 Mountain/5','ART TOUR PASS')
    }
    if ([version]$Version -ge [version]'0.1.8') {
        Test-PlaytestRun 'market' ($window + @('--fixed-fps','60','--quit-after','2100','--','--qa-market',('"' + $run + '"'))) @(
            'MARKET Crossroads','MARKET LanternRow','MARKET SealedCourt','MARKET Bridgehead','MARKET Causeway',
            'MARKET AgainstFlow','MARKET SpiritMarket','MARKET Playhouse','MARKET Stairway','MARKET TOUR PASS')
    }
}
finally {
    foreach ($key in $before.Keys) { [Environment]::SetEnvironmentVariable($key,$before[$key],'Process') }
}
Write-Output "Portable build verified in $($player.DirectoryName)"
