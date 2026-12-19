# Test our zip from its own copy. Both storage and .NET lookup are isolated.
param([ValidatePattern('^\d+\.\d+\.\d+(?:-(?:dev|rc)\.\d+)?$')][string]$Version = '0.4.4-dev.2')
$ErrorActionPreference = 'Stop'
$numericVersion = [regex]::Match($Version, '^\d+\.\d+\.\d+').Value
$gameVersion = [version]$numericVersion
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$archive = Join-Path $root "output/playtest/MingYu-$Version-Win64.zip"
$title = [regex]::Match([IO.File]::ReadAllText((Join-Path $root 'MingYu/project.godot')), '(?m)^config/name="([^"]+)"').Groups[1].Value
$run = Join-Path $root ('output/runtime-check/portable-' + [guid]::NewGuid().ToString('N').Substring(0,12))
$dest = Join-Path $run 'New Folder'
New-Item -ItemType Directory -Path $dest -Force | Out-Null
Write-Output "Testing under $dest"
# Reject archives whose non-ASCII entry names cannot be decoded. The 0.1.x
# packages written with UTF8Encoding(false) lacked the ZIP UTF-8 name flag.
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [IO.Compression.ZipFile]::OpenRead($archive)
try {
    $topFolders = @($zip.Entries | ForEach-Object { ($_.FullName -replace '\\','/').Split('/')[0] } | Sort-Object -Unique)
    $gameExe = "$title $Version/$title.exe"
    if ($topFolders.Count -ne 1 -or $topFolders[0] -ne "$title $Version" -or
        !($zip.Entries | Where-Object { ($_.FullName -replace '\\','/') -eq $gameExe })) {
        throw "ZIP folder or executable name could not be decoded: $($topFolders -join ', ')"
    }
} finally {
    $zip.Dispose()
}
Expand-Archive -LiteralPath $archive -DestinationPath $dest
# The private .NET runtime also contains createdump.exe. Only the game
# executable lives at the top level next to the project pack.
$folders = @(Get-ChildItem -LiteralPath $dest -Directory)
if ($folders.Count -ne 1) { throw 'Expected one game folder' }
$players = @(Get-ChildItem -LiteralPath $folders[0].FullName -File -Filter '*.exe')
if ($players.Count -ne 1 -or $players[0].VersionInfo.ProductVersion -ne "$numericVersion.0" -or
    $players[0].VersionInfo.FileVersion -ne "$numericVersion.0") {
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
    $sevenRooms = $gameVersion -ge [version]'0.1.7'
    $lastRoute = if ($sevenRooms) { 7 } else { 3 }
    $checks = @('MINGYU checks failed: 0') + @(0..$lastRoute | ForEach-Object { "ROUTE $_ WIN" })
    if ($gameVersion -ge [version]'0.3.0') {
        $checks += @(
            'EXPEDITION Soul seed=18 style=0 WIN', 'EXPEDITION Orbit seed=19 style=0 WIN',
            'EXPEDITION Mountain seed=20 style=0 WIN', 'EXPEDITION Soul seed=23 style=1 WIN',
            'EXPEDITION Orbit seed=29 style=2 WIN')
    }
    if ($gameVersion -ge [version]'0.4.0') {
        $checks += @(
            'PASS clear beat: whole-world slow lasts 1.00s plus 0.25s recovery',
            'PASS health curve: real 220 blade restored',
            'PASS overhead bars: boss health and stance match at double width and thicker',
            'PASS boss activation: B practice and all three expedition boss sites awaken',
            'PASS boss rush: lane-closing lunge from 7m hits 130', 'PASS boss verdict: heavy finisher deals 180',
            'PASS wheel storm: guard cannot stop six tracking swords',
            'PASS linked cue live awakened king:')
    }
    if ($gameVersion -ge [version]'0.4.0' -and $gameVersion -lt [version]'0.4.2') {
        $checks += 'PASS staged waves: later forward stations are held'
    }
    if ($gameVersion -ge [version]'0.4.1') {
        $checks += @(
            'PASS R wind-up inhales every light enemy within its reach to the bell; pike, elite and outside light stay put; no early damage',
            'PASS R releases once for 312, kills the inhaled light trio, leaves the outside blade and keeps one hit stop plus one release and one impact kick',
            'PASS wide R matches the 8.75m wave and inhales its outer marked victims; four marks reset E',
            'PASS ultimate beat holds at 34% for 0.16s, eases back in 0.10s and always restores 100%',
            'PASS R contact starts one 34% launch beat on the first body, stamps only targets already hit and adds the contact camera kick',
            'PASS during the beat the hero and shockwave keep full speed; only launched-body presentation time runs at 34%',
            'PASS linked cue glyphs: one blade per committed hit, wider rows for triple, larger hotter follow-up seal',
            'PASS linked cue live elite: captain thrust shows 1/2, handoff and follow sweep keep 2/2; one two-tick follow-up sound',
            'PASS linked cue live awakened king: Rain stays unmarked and silent; real Triple advances 1/3 -> handoff 2/3 -> 3/3 with two follow-up sounds, clears after Verdict')
    }
    if ($gameVersion -ge [version]'0.4.3') {
        $checks += @(
            'PASS expedition density: normals 20-32, elites 22-30, in 4-6 advancing squads',
            'PASS advancing waves: next pack waits for the hero to advance, then materialises already hostile (no idle-on-screen guard radius)',
            'PASS streets: different entries and side formations for all twenty routes',
            'PASS pace: normal and elite offers cover all ten arenas')
    } elseif ($gameVersion -ge [version]'0.4.2') {
        $checks += @(
            'PASS expedition density: normals 20-32, elites 22-30, in thick forward squads',
            'PASS advancing waves: next pack waits for the hero to advance, then materialises already hostile (no idle-on-screen guard radius)')
    }
    if ($gameVersion -ge [version]'0.4.4') {
        $checks += @(
            'PASS cinnabar: sweep includes contact margins on radius and both sides',
            'PASS cinnabar: no restart on travel, clears on break',
            'PASS cinnabar: distinct lance and rush half-widths, captured origin and tip',
            'PASS cinnabar: quake all around, rain only at independent landings',
            'PASS ink: no impact during the windup or on the release pose',
            'PASS ink: thrust keeps the exact warning footprint and starts on the damage tick',
            'PASS ink: return windup can face away while the first stroke stays in place',
            'PASS ink: linked stroke retires before its sparks to leave the next warning clear',
            'PASS ink: parry freezes one backhand at contact without replaying it',
            'PASS ink: changing rooms hides every mark and clears pending embers',
            'PASS ink: an interrupted warning never emits a phantom stroke',
            'PASS ink: sidestepping a hex leaves its undamaging burst at the original seal',
            'PASS ink: rush starts at the locked origin and spans the full lane after the king moves',
            'PASS ink: the six falling swords produce no duplicate rings or caster strike')
    }
    Test-PlaytestRun 'checks' @('--headless','--quit-after','5','--','--qa-check') $checks
    $hostLog = [IO.File]::ReadAllText($trace)
    if (!$hostLog.Contains('Executing as a self-contained app') -or
        !$hostLog.Contains((Join-Path $data 'coreclr.dll'))) { throw 'Did not load the local runtime' }
    $env:DOTNET_HOST_TRACE = '0'
    $window = @('--windowed','--position','-6000,-5000','--resolution','1280x720')
    Test-PlaytestRun 'title' ($window + @('--quit-after','100')) @('Godot Engine','OpenGL')
    $tourChecks = @('CROWD PASS','PRACTICE PASS','GUARD PASS','COUNTER PASS normal','COUNTER PASS gold','COUNTER PASS break','TOUR PASS')
    if ($gameVersion -ge [version]'0.3.0') {
        $tourChecks += @('FIELD PASS','NIGHT PASS','NIGHT CAMPAIGN PASS',
            'SCHOOLS PASS branching expedition / one reward per room / seal then school / walk-in elite exit in',
            'LIVE RUN Orbit WIN', 'TOUR PASS title-click / pause / branching doors / single reward x7 / eight rooms / boss win / replay')
    } elseif ($sevenRooms) {
        $tourChecks += @('FIELD PASS','NIGHT PASS','NIGHT CAMPAIGN PASS','UI Win room 7')
    } else {
        $tourChecks += 'UI Win room 5'
    }
    Test-PlaytestRun 'tour' ($window + @('--quit-after','4800','--','--qa-tour',('"' + $run + '"'))) $tourChecks
    Test-PlaytestRun 'combat' ($window + @('--fixed-fps','60','--quit-after','900','--','--qa-combat',('"' + $run + '"'))) @(
        'TAKE 3 frame=582 hits=14 kills=6 life=900','TAKE 4 frame=736 hits=12 kills=12 life=900','COMBAT TOUR PASS')
    if ($gameVersion -ge [version]'0.1.5') {
        $tour = [IO.File]::ReadAllText((Join-Path $run 'tour.log'))
        if (!$tour.Contains('ARTS PASS') -or !$tour.Contains('SCHOOLS PASS')) { throw 'Missing trial or mixed reward checks' }
        Test-PlaytestRun 'arts' ($window + @('--fixed-fps','60','--quit-after','1550','--','--qa-arts',('"' + $run + '"'))) @(
            'CLIP 0 Soul/1','CLIP 1 Soul/5','CLIP 2 Orbit/1','CLIP 3 Orbit/5',
            'CLIP 4 Mountain/1','CLIP 5 Mountain/5','ART TOUR PASS')
    }
    if ($gameVersion -ge [version]'0.1.8') {
        Test-PlaytestRun 'market' ($window + @('--fixed-fps','60','--quit-after','2100','--','--qa-market',('"' + $run + '"'))) @(
            'MARKET Crossroads','MARKET LanternRow','MARKET SealedCourt','MARKET Bridgehead','MARKET Causeway',
            'MARKET AgainstFlow','MARKET SpiritMarket','MARKET Playhouse','MARKET Stairway','MARKET TOUR PASS')
    }
    if ($gameVersion -ge [version]'0.2.0') {
        $world = Join-Path $run 'world'
        $break = Join-Path $run 'break'
        New-Item -ItemType Directory -Path $world,$break -Force | Out-Null
        Test-PlaytestRun 'world' ($window + @('--fixed-fps','60','--quit-after','1800','--','--qa-world',('"' + $world + '"'))) @(
            'WORLD TOUR PASS ten halls / thirty stations')
        Test-PlaytestRun 'break' ($window + @('--fixed-fps','60','--quit-after','1200','--','--qa-break',('"' + $break + '"'))) @(
            'BREAK crate damaged health=34/120','BREAK crate destroyed alive=False health=0',
            'BREAK TOUR PASS intact / damaged / shattered')
        $worldShots = @(Get-ChildItem -LiteralPath $world -File -Filter 'real-world-*.png')
        $breakShots = @(Get-ChildItem -LiteralPath $break -File -Filter 'real-map-crate-*.png')
        if ($worldShots.Count -ne 30 -or $breakShots.Count -ne 3) {
            throw "Expected 30 world and 3 break screenshots, got $($worldShots.Count) and $($breakShots.Count)"
        }
    }
}
finally {
    foreach ($key in $before.Keys) { [Environment]::SetEnvironmentVariable($key,$before[$key],'Process') }
}
Write-Output "Portable build verified in $($player.DirectoryName)"
