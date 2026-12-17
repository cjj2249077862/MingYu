# Run from PowerShell on the local Windows dev machine.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$work = Join-Path $root 'output\runtime-check'
$engine = 'D:\coder\soft\godot\Godot_v4.7.2_mono_console.exe'
$before = @{}
foreach ($name in 'DOTNET_ROOT','Path','DOTNET_CLI_TELEMETRY_OPTOUT','DOTNET_CLI_HOME','NUGET_PACKAGES','APPDATA','LOCALAPPDATA') {
    $before[$name] = [Environment]::GetEnvironmentVariable($name, 'Process')
}
Push-Location -LiteralPath (Join-Path $root 'MingYu')
try {
    $env:DOTNET_ROOT = Join-Path $env:ProgramFiles 'dotnet'
    $env:Path = $env:DOTNET_ROOT + ';' + $env:Path
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
    $env:DOTNET_CLI_HOME = $work
    $env:NUGET_PACKAGES = Join-Path $work 'nuget'
    $env:APPDATA = $work
    $env:LOCALAPPDATA = $work
    New-Item -ItemType Directory -Path $work -Force | Out-Null
    dotnet build --nologo -p:UseSharedCompilation=false -v:minimal
    if ($LASTEXITCODE -ne 0) { throw 'C# build failed' }
    & $engine --headless --path . --quit-after 3 -- --qa-check
    if ($LASTEXITCODE -ne 0) { throw 'Simulation checks failed' }
    $launcher = Join-Path $root (([string][char]0x9e23) + [char]0x72f1 + '.exe')
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    & $compiler /nologo /target:winexe /platform:x64 /codepage:65001 /optimize+ /reference:System.Windows.Forms.dll "/out:$launcher" (Join-Path $PSScriptRoot 'LocalPlayer.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Launcher build failed' }
    Write-Output $launcher
} finally {
    Pop-Location
    foreach ($name in $before.Keys) {
        [Environment]::SetEnvironmentVariable($name, $before[$name], 'Process')
    }
}
