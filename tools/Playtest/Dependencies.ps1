# Pin both downloads to the distribution used for the 4.7.2 / .NET 10 playtest.
# The Godot mono TPZ is a multi-platform ZIP. Only fetch its win64 release entry.
param([Parameter(Mandatory)][string]$Cache)
$ErrorActionPreference = 'Stop'

function Confirm-PlaytestFile([string]$File, [string]$Hash) {
    if (!(Test-Path -LiteralPath $File -PathType Leaf) -or
        (Get-FileHash -LiteralPath $File -Algorithm SHA256).Hash -ne $Hash) {
        throw "Missing or mismatched dependency: $File"
    }
}

$templates = Join-Path $Cache 'Godot/export_templates/4.7.2.stable.mono'
$feed = Join-Path $Cache 'feed'
New-Item -ItemType Directory -Path $templates, $feed -Force | Out-Null
$exe = Join-Path $templates 'windows_release_x86_64.exe'
if (!(Test-Path -LiteralPath $exe)) {
    $piece = Join-Path $Cache 'win64-release.zipchunk'
    if (!(Test-Path -LiteralPath $piece)) {
        $url = 'https://github.com/godotengine/godot-builds/releases/download/4.7.2-stable/Godot_v4.7.2-stable_mono_export_templates.tpz'
        & curl.exe --fail --show-error --location --retry 2 --max-time 300 --range '1164599829-1202595640' --max-filesize 37995812 --output "$piece.download" $url
        if ($LASTEXITCODE -ne 0) { throw 'Could not download the Godot Windows template' }
        Move-Item -LiteralPath "$piece.download" -Destination $piece
    }
    Confirm-PlaytestFile $piece 'A40AC5C5B6DD9124A6B2D85F33859DD3BF83D8D7FAE9196F5F0C400FEF70883C'
    $bytes = [IO.File]::ReadAllBytes($piece)
    $offset = 30 + [BitConverter]::ToUInt16($bytes, 26) + [BitConverter]::ToUInt16($bytes, 28)
    $stream = [IO.MemoryStream]::new($bytes, $offset, $bytes.Length - $offset)
    $inflater = [IO.Compression.DeflateStream]::new($stream, [IO.Compression.CompressionMode]::Decompress)
    $output = [IO.File]::Create($exe)
    try { $inflater.CopyTo($output) }
    finally { $output.Dispose(); $inflater.Dispose(); $stream.Dispose() }
}
Confirm-PlaytestFile $exe '16E0EC3CFD398B938F514DE95FF2474B532B5061ADA78F92226DBA3F7584D55D'
Set-Content -LiteralPath (Join-Path $templates 'version.txt') -Value '4.7.2.stable.mono' -Encoding Ascii

$package = 'microsoft.netcore.app.runtime.win-x64.10.0.16.nupkg'
$path = Join-Path $feed $package
if (!(Test-Path -LiteralPath $path)) {
    $url = "https://api.nuget.org/v3-flatcontainer/microsoft.netcore.app.runtime.win-x64/10.0.16/$package"
    & curl.exe --fail --show-error --location --retry 2 --max-time 300 --output "$path.download" $url
    if ($LASTEXITCODE -ne 0) { throw 'Could not download the .NET Windows runtime' }
    Move-Item -LiteralPath "$path.download" -Destination $path
}
Confirm-PlaytestFile $path 'E5ECD16B22CC7E7268A7974845E343F893749E17D60A0C5AF3913401C534BCFC'
