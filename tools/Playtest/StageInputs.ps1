# Allow-list project inputs. Do not stage caches, player feedback or local QA logs.
function Get-PlaytestInputs([string]$Source) {
    $base = (Resolve-Path -LiteralPath $Source).Path
    $roots = 'Art','Audio','Combat','Interface','Run','Tests','Content','Session','Build','World','Profile','Enemies','Practice'
    $files = [Collections.Generic.List[string]]::new()
    foreach ($required in 'Main.cs','Main.tscn','MingYu.csproj','NuGet.Config','project.godot') {
        if (!(Test-Path -LiteralPath (Join-Path $base $required) -PathType Leaf)) { throw "Missing project input $required" }
        $files.Add($required)
    }
    foreach ($root in $roots) {
        $folder = Join-Path $base $root
        if (!(Test-Path -LiteralPath $folder)) { continue }
        foreach ($file in Get-ChildItem -LiteralPath $folder -File -Recurse) {
            $rel = $file.FullName.Substring($base.Length + 1).Replace('\','/')
            if ($rel -match '/(\.godot|bin|obj|\.git|samples|logs)/') { continue }
            if ($file.Extension -eq '.cs' -or
                ($root -eq 'Art' -and $file.Extension -in '.glb','.import','.png','.gdshader','.gdshaderinc','.tres','.tscn')) {
                $files.Add($rel)
            }
        }
    }
    $manifest = Join-Path $base 'Content/manifest.json'
    if (Test-Path -LiteralPath $manifest) {
        $files.Add('Content/manifest.json')
        $data = Get-Content -Raw -Encoding UTF8 -LiteralPath $manifest | ConvertFrom-Json
        if ($data.schema -ne 1 -or !$data.tables) { throw 'Invalid content manifest' }
        foreach ($table in $data.tables.PSObject.Properties) {
            $name = $table.Value
            if ($name -cnotmatch '^[a-z][a-z0-9_]*\.json$' -or $files.Contains("Content/$name") -or
                !(Test-Path -LiteralPath (Join-Path $base "Content/$name") -PathType Leaf)) {
                throw "Missing, repeated or invalid table: $name"
            }
            $files.Add("Content/$name")
        }
    } elseif (Test-Path -LiteralPath (Join-Path $base 'Content')) {
        throw 'Missing Content/manifest.json'
    }
    foreach ($file in Get-ChildItem -LiteralPath $base -Recurse -File -Filter '*.cs') {
        $rel = $file.FullName.Substring($base.Length + 1).Replace('\','/')
        if ($rel -notmatch '(^|/)(\.godot|bin|obj|\.git|samples|logs|玩家反馈)/' -and !$files.Contains($rel)) {
            throw "Unclassified runtime source: $rel"
        }
    }
    $files | Sort-Object
}

function Test-PlaytestInputs([string]$Source, [string]$Project) {
    foreach ($rel in Get-PlaytestInputs $Source) {
        $dest = Join-Path $Project $rel
        if (!(Test-Path -LiteralPath $dest -PathType Leaf) -or
            (Get-FileHash -LiteralPath $dest).Hash -ne (Get-FileHash -LiteralPath (Join-Path $Source $rel)).Hash) {
            throw "Missing or changed staged input: $rel"
        }
    }
}

function Copy-PlaytestInputs([string]$Source, [string]$Project) {
    $paths = @(Get-PlaytestInputs $Source)
    foreach ($rel in $paths) {
        $dest = Join-Path $Project $rel
        [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($dest))
        [IO.File]::Copy((Join-Path $Source $rel), $dest)
    }
    Test-PlaytestInputs $Source $Project
    Write-Output "Verified $($paths.Count) project inputs in $Project"
}
