# Run from PowerShell. Only the staging copy is imported, exported and branded.
param(
    [ValidatePattern('^\d+\.\d+\.\d+$')][string]$Version = '0.4.2',
    [string]$Editor = 'D:\coder\soft\godot\Godot_v4.7.2_mono_console.exe',
    # Optional frozen source tree, for rebuilding a release while development continues.
    [string]$Source = ''
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$cache = Join-Path $root 'output/runtime-check/release-cache'
$source = if ($Source) { (Resolve-Path -LiteralPath $Source).Path } else { Join-Path $root 'MingYu' }
$project = Join-Path $cache ('job-' + [guid]::NewGuid().ToString('N').Substring(0, 12) + '/project')
$job = Split-Path -Parent $project
$publish = Join-Path $root 'output/playtest'
$zip = Join-Path $publish "MingYu-$Version-Win64.zip"
if (Test-Path -LiteralPath $zip) { throw "Keep or move the previous package before rebuilding: $zip" }
if (!(Test-Path -LiteralPath $Editor -PathType Leaf)) { throw "Missing Godot console: $Editor" }
$utf8 = [Text.UTF8Encoding]::new($false)
$settings = [IO.File]::ReadAllText((Join-Path $source 'project.godot'))
$title = [regex]::Match($settings, '(?m)^config/name="([^"]+)"').Groups[1].Value
if (!$title -or $title.IndexOfAny([IO.Path]::GetInvalidFileNameChars()) -ge 0) { throw 'Invalid game title' }
$release = Join-Path $job "$title $Version"
$player = Join-Path $release "$title.exe"
$notices = Join-Path $release 'Licenses'

function Invoke-PlaytestEditor([string]$Name, [string[]]$Options) {
    $log = Join-Path $job "$Name.log"
    Write-Output "Godot $Name"
    & $Editor --headless --path $project --log-file $log @Options > (Join-Path $job "$Name.stdout.txt")
    if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $log) -or
        (Select-String -LiteralPath $log -Pattern 'ERROR:|SCRIPT ERROR:|WARNING:' -Quiet)) {
        throw "Godot $Name failed, see $log"
    }
}

& (Join-Path $PSScriptRoot 'Dependencies.ps1') -Cache $cache
New-Item -ItemType Directory -Path $project,$notices,$publish -Force | Out-Null
Write-Output "Work directory: $job"
foreach ($folder in 'Art','Audio','Combat','Interface','Run','Tests') {
    $target = Join-Path $project $folder
    New-Item -ItemType Directory -Path $target | Out-Null
    Get-ChildItem -LiteralPath (Join-Path $source $folder) -File -Filter '*.cs' | Copy-Item -Destination $target
}
Copy-Item -LiteralPath (Join-Path $source 'Art/Market') -Destination (Join-Path $project 'Art/Market') -Recurse
Copy-Item -LiteralPath (Join-Path $source 'Art/Lion') -Destination (Join-Path $project 'Art/Lion') -Recurse
Copy-Item -LiteralPath (Join-Path $source 'Art/Guardians') -Destination (Join-Path $project 'Art/Guardians') -Recurse
Copy-Item -LiteralPath (Join-Path $source 'Art/FieldProps') -Destination (Join-Path $project 'Art/FieldProps') -Recurse
Copy-Item -LiteralPath (Join-Path $source 'Art/FieldStructures') -Destination (Join-Path $project 'Art/FieldStructures') -Recurse
foreach ($name in 'Main.cs','Main.tscn','MingYu.csproj') {
    Copy-Item -LiteralPath (Join-Path $source $name) -Destination $project
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Bell.svg') -Destination $project
$settings = $settings.Replace('[application]', ('[application]' + [Environment]::NewLine +
    'config/icon="res://Bell.svg"' + [Environment]::NewLine + 'config/version="' + $Version + '"'))
[IO.File]::WriteAllText((Join-Path $project 'project.godot'), $settings, $utf8)
$preset = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'Windows.cfg')).Replace('@VERSION@', $Version)
[IO.File]::WriteAllText((Join-Path $project 'export_presets.cfg'), $preset, $utf8)
[xml]$config = [IO.File]::ReadAllText((Join-Path $source 'NuGet.Config'))
$config.configuration.packageSources.add.SetAttribute('value', (Join-Path (Split-Path -Parent $Editor) 'GodotSharp/Tools/nupkgs'))
$feed = $config.CreateElement('add')
$feed.SetAttribute('key','playtest-runtime')
$feed.SetAttribute('value',(Join-Path $cache 'feed'))
[void]$config.configuration.packageSources.AppendChild($feed)
$config.Save((Join-Path $project 'NuGet.Config'))

$vars = @{
    DOTNET_ROOT = (Join-Path $env:ProgramFiles 'dotnet')
    DOTNET_CLI_HOME = $cache
    DOTNET_CLI_TELEMETRY_OPTOUT = '1'
    DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
    DOTNET_NOLOGO = '1'
    NUGET_PACKAGES = (Join-Path $cache 'nuget')
    APPDATA = $cache
    LOCALAPPDATA = $cache
    UseSharedCompilation = 'false'
    DisableTransitiveFrameworkReferenceDownloads = 'true'
    RuntimeFrameworkVersion = '10.0.16'
    DebugType = 'None'
    DebugSymbols = 'false'
}
$vars['Path'] = $vars.DOTNET_ROOT + ';' + $env:Path
$before = @{}
Push-Location -LiteralPath $project
try {
    foreach ($key in $vars.Keys) {
        $before[$key] = [Environment]::GetEnvironmentVariable($key,'Process')
        [Environment]::SetEnvironmentVariable($key,$vars[$key],'Process')
    }
    & dotnet new sln --name MingYu --format sln --no-update-check | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Cannot create isolated export solution' }
    & dotnet sln MingYu.sln add MingYu.csproj | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Cannot add game project to export solution' }
    Invoke-PlaytestEditor 'import' @('--import')
    Invoke-PlaytestEditor 'export' @('--export-release','Windows Desktop',$player)
    Invoke-PlaytestEditor 'licenses' @('--script',(Join-Path $PSScriptRoot 'Licenses.gd'),'--quit-after','5','--',$notices)
    $runtime = Join-Path $env:NUGET_PACKAGES 'microsoft.netcore.app.runtime.win-x64/10.0.16'
    foreach ($file in 'LICENSE.TXT','THIRD-PARTY-NOTICES.TXT') {
        Copy-Item -LiteralPath (Join-Path $runtime $file) -Destination (Join-Path $notices "DotNet-$file")
    }
}
finally {
    Pop-Location
    foreach ($key in $before.Keys) { [Environment]::SetEnvironmentVariable($key,$before[$key],'Process') }
}

$guide = Get-ChildItem -LiteralPath $PSScriptRoot -File -Filter '*.txt'
if (@($guide).Count -ne 1) { throw 'Expected one playtest guide' }
$prose = [IO.File]::ReadAllText($guide.FullName).Replace('@VERSION@',$Version) -replace '\r?\n',"`r`n"
[IO.File]::WriteAllText((Join-Path $release $guide.Name), $prose, [Text.UTF8Encoding]::new($true))
$data = Join-Path $release 'data_MingYu_windows_x86_64'
foreach ($file in 'GodotSharp.dll','MingYu.dll','hostfxr.dll','hostpolicy.dll','coreclr.dll','MingYu.runtimeconfig.json') {
    if (!(Test-Path -LiteralPath (Join-Path $data $file) -PathType Leaf)) { throw "Missing $file" }
}
if (!(Test-Path -LiteralPath $player) -or !(Test-Path -LiteralPath (Join-Path $release "$title.pck"))) {
    throw 'Player or resource pack missing'
}
$unwanted = Get-ChildItem -LiteralPath $release -Recurse -File -Force |
    Where-Object { $_.Extension -match '^\.(cs|pdb|csproj|sln|gd|log|cfg|ps1|config)$' -or $_.Name -eq 'GodotSharpEditor.dll' }
if ($unwanted) { throw "Unexpected development files: $($unwanted.Name)" }
Add-Type -AssemblyName System.IO.Compression.FileSystem
# Keep the default UTF-8 entry-name encoding. Passing UTF8Encoding(false) wrote
# UTF-8 bytes without setting the ZIP UTF-8 name flag (bit 11), so some Windows
# extraction tools displayed the Chinese folder and file names as mojibake.
[IO.Compression.ZipFile]::CreateFromDirectory($release, $zip, [IO.Compression.CompressionLevel]::Optimal, $true)
$archive = [IO.Compression.ZipFile]::OpenRead($zip)
try {
    $expectedEntries = @{}
    foreach ($file in Get-ChildItem -LiteralPath $release -Recurse -File -Force) {
        $relative = $file.FullName.Substring($release.TrimEnd('\').Length + 1)
        $expectedEntries["$title $Version\$relative"] = $file.Length
    }
    if ($archive.Entries.Count -ne $expectedEntries.Count) {
        throw "ZIP entry count mismatch: $($archive.Entries.Count) instead of $($expectedEntries.Count)"
    }
    foreach ($entry in $archive.Entries) {
        if (!$expectedEntries.ContainsKey($entry.FullName)) { throw "ZIP entry name mismatch: $($entry.FullName)" }
        if ($entry.Length -ne $expectedEntries[$entry.FullName]) { throw "ZIP entry length mismatch: $($entry.FullName)" }
    }
} finally {
    $archive.Dispose()
}
Get-Item -LiteralPath $zip | Select-Object FullName, Length
Get-FileHash -LiteralPath $zip -Algorithm SHA256 | Format-List
