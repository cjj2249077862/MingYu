# Run from the MingYu repository root. Reads files only, no engine or Git index refresh.
$ErrorActionPreference = 'Stop'
if (!(Test-Path -LiteralPath 'MingYu/project.godot' -PathType Leaf)) {
    throw 'Run Get-Context.ps1 from the MingYu repository root.'
}

function Read-MingyuVersion([string]$File, [string]$Pattern) {
    if (Test-Path -LiteralPath $File -PathType Leaf) {
        $hit = Select-String -LiteralPath $File -Encoding UTF8 -Pattern $Pattern | Select-Object -First 1
        if ($hit) { return $hit.Matches[0].Groups[1].Value }
    }
    return 'unknown'
}

$number = '(\d+\.\d+\.\d+(?:-(?:dev|rc)\.\d+)?)'
$title = Read-MingyuVersion 'MingYu/Interface/Menus.cs' ('M I N G\s+Y U\s*/\s*' + $number + '"')
$record = Read-MingyuVersion 'VERSION.md' ('^\*\*.*?\u672c\u673a.*?v' + $number + '\b')
$change = Read-MingyuVersion 'CHANGELOG.md' ('^###\s+v?' + $number + '\b')
"Menus.cs (source only) = $title"
"VERSION.md (local)    = $record"
"CHANGELOG.md (first)  = $change"
if (@($title, $record, $change) -contains 'unknown' -or $title -ne $record -or $title -ne $change) {
    Write-Warning 'Version records differ or could not be parsed. Check sources and matching evidence.'
}

$latest = $null
if (Test-Path -LiteralPath 'output/playtest' -PathType Container) {
    $latest = Get-ChildItem -LiteralPath 'output/playtest' -File -Filter 'MingYu-*-Win64.zip' |
        Where-Object { $_.Name -match '^MingYu-\d+\.\d+\.\d+-Win64\.zip$' } |
        Sort-Object { [version]($_.Name.Split('-')[1]) } -Descending | Select-Object -First 1
}
if ($latest) { "Highest local ZIP by number (unverified) = $($latest.Name) ($($latest.Length) bytes)" }
else { 'No matching local ZIP found. Delivery status unknown.' }

if ((Test-Path -LiteralPath '.git') -and (Get-Command git -ErrorAction SilentlyContinue)) {
    git --no-optional-locks log -1 --oneline
    if ($LASTEXITCODE) { Write-Warning 'Could not identify HEAD.' }
    git --no-optional-locks -c core.quotepath=false status --short --branch --untracked-files=all
    if ($LASTEXITCODE) { throw 'Git status failed. Inspect the worktree before editing.' }
} else { Write-Warning 'No local Git metadata or Git executable. Inspect the baseline manually.' }

$dir = 'mywork/codex/agent-tasks'
$claims = @{}
"Local task cards ($dir, advisory only)"
if (Test-Path -LiteralPath $dir -PathType Container) {
    foreach ($file in Get-ChildItem -LiteralPath $dir -File -Filter '*.json') {
        try {
            $task = Get-Content -LiteralPath $file.FullName -Raw -Encoding UTF8 | ConvertFrom-Json
            if ($task.state -eq 'done') { continue }
            if ($task.state -notin @('active','blocked','ready') -or $task.write -isnot [array]) {
                throw 'Invalid state or write list'
            }
            "  $($file.Name) [$($task.state)] $($task.goal)"
            foreach ($path in $task.write) {
                $key = $path.Trim().Replace('\','/') -replace '^\./',''
                if (!$key -or $key -match '(^|/)\.\.(/|$)|[*?:]|^/|/$') { throw 'Expected a repository-relative filename' }
                "    $key"
                if ($claims.ContainsKey($key) -and $claims[$key] -ne $file.Name) {
                    Write-Warning "OVERLAP $key ($($claims[$key]), $($file.Name))"
                }
                $claims[$key] = $file.Name
            }
        } catch { Write-Warning "Check task card $($file.Name) manually. $($_.Exception.Message)" }
    }
}
'Only declared files in this worktree are compared. No lock is acquired.'
