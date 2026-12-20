#requires -Version 5.1
[CmdletBinding(SupportsShouldProcess)]
param(
    [Parameter(Mandatory=$true,Position=0)]
    [ValidateSet('init','adr')]
    [string]$Action,

    [Parameter(Mandatory=$true)]
    [ValidateNotNullOrEmpty()]
    [string]$Path,

    [string]$Name,
    [string]$Title,
    [string]$Slug
)

$ErrorActionPreference = 'Stop'
$plainUtf8 = [Text.UTF8Encoding]::new($false)
$source = Split-Path -Parent $PSScriptRoot

function Test-Heading([string]$Value, [string]$Parameter) {
    if ([string]::IsNullOrWhiteSpace($Value) -or $Value.Length -gt 160 -or $Value -match '[\x00-\x1f\x7f]') {
        throw ('Enter a single line (1-160 characters) for -' + $Parameter + '.')
    }
}

function Get-LiteralEntry([string]$ItemPath) {
    Get-Item -LiteralPath $ItemPath -Force -ErrorAction SilentlyContinue
}

function Confirm-LocalEntry([System.IO.FileSystemInfo]$Item) {
    if ($null -ne $Item -and ($Item.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw ('Links and junctions cannot be used as project-kit destinations: ' + $Item.FullName)
    }
}

function Get-Destination([string]$RelativePath) {
    # Only call with internal relative paths; an ADR slug is validated first.
    $cursor = $root
    $parts = $RelativePath.Split('/')
    for ($i = 0; $i -lt $parts.Length; $i++) {
        $cursor = Join-Path $cursor $parts[$i]
        $entry = Get-LiteralEntry $cursor
        Confirm-LocalEntry $entry
        if ($null -ne $entry -and $i -lt ($parts.Length - 1) -and -not $entry.PSIsContainer) {
            throw ('Expected a directory at ' + $cursor)
        }
    }
    return $cursor
}

function Write-NewMarkdown([string]$File, [string]$Content) {
    [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($File)) | Out-Null
    $bytes = $plainUtf8.GetBytes($Content.TrimEnd() + [Environment]::NewLine)
    $stream = [IO.File]::Open($File, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::None)
    try { $stream.Write($bytes, 0, $bytes.Length) }
    finally { $stream.Dispose() }
}

$provider = $null
$drive = $null
$root = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Path, [ref]$provider, [ref]$drive)
if ($provider.Name -ne 'FileSystem') { throw 'Select a project directory on a filesystem.' }
$root = [IO.Path]::GetFullPath($root)
for ($ancestor = [IO.DirectoryInfo]::new($root); $null -ne $ancestor; $ancestor = $ancestor.Parent) {
    $entry = Get-LiteralEntry $ancestor.FullName
    Confirm-LocalEntry $entry
    if ($null -ne $entry -and -not $entry.PSIsContainer) {
        throw ('Expected a directory at ' + $ancestor.FullName)
    }
}

if ($Action -eq 'init') {
    if ($PSBoundParameters.ContainsKey('Title') -or $PSBoundParameters.ContainsKey('Slug')) {
        throw '-Title and -Slug are for the adr action.'
    }
    if (-not $PSBoundParameters.ContainsKey('Name')) { $Name = [IO.DirectoryInfo]::new($root).Name }
    Test-Heading $Name 'Name'
    $templates = [ordered]@{
        'agent.md'                         = 'tools/templates/agent.md'
        'AGENTS.md'                        = 'tools/templates/AGENTS.md'
        'CLAUDE.md'                        = 'tools/templates/CLAUDE.md'
        'docs/dev/PROJECT.md'              = 'tools/templates/PROJECT.md'
        'docs/dev/HANDOFF.md'              = 'tools/templates/HANDOFF.md'
        'docs/dev/README.md'               = 'docs/dev/README.md'
        'docs/dev/sessions/_template.md'   = 'docs/dev/sessions/_template.md'
        'docs/architecture/_template.md'   = 'docs/architecture/_template.md'
    }
    # Prepare and validate the whole plan before making any changes.
    $plan = foreach ($relative in $templates.Keys) {
        $file = Get-Destination $relative
        $existing = Get-LiteralEntry $file
        if ($null -ne $existing -and $existing.PSIsContainer) { throw ('Expected a file at ' + $file) }
        $body = [IO.File]::ReadAllText((Join-Path $source $templates[$relative]))
        if ($relative -eq 'docs/dev/PROJECT.md') { $body = $body.Replace('{{PROJECT_NAME}}', $Name) }
        [pscustomobject]@{Path=$file; Relative=$relative; Content=$body; Exists=($null -ne $existing)}
    }
    foreach ($item in $plan) {
        if ($item.Exists) { Write-Output ('Kept    ' + $item.Relative); continue }
        if ($PSCmdlet.ShouldProcess($item.Path, 'Create project document')) {
            Write-NewMarkdown $item.Path $item.Content
            Write-Output ('Created ' + $item.Relative)
        }
    }
    return
}

if ($PSBoundParameters.ContainsKey('Name')) { throw '-Name is for the init action.' }
Test-Heading $Title 'Title'
if ($Slug -cnotmatch '\A[a-z0-9]+(?:-[a-z0-9]+)*\z' -or $Slug.Length -gt 64) {
    throw 'Use an ASCII lowercase slug such as static-hosting (1-64 characters).'
}
if (-not (Test-Path -LiteralPath $root -PathType Container)) {
    throw 'The project folder does not exist. Run init first or select an existing project.'
}
$template = Get-Destination 'docs/architecture/_template.md'
if (-not (Test-Path -LiteralPath $template -PathType Leaf)) {
    $template = Join-Path $source 'docs/architecture/_template.md'
}
# Reserve the next number from the local project; coordinate parallel branches before merging.
$folder = Split-Path -Parent (Get-Destination 'docs/architecture/_template.md')
$highest = 0
if (Test-Path -LiteralPath $folder -PathType Container) {
    foreach ($file in (Get-ChildItem -LiteralPath $folder -File)) {
        if ($file.Name -match '^adr-(\d{4,9})-.*\.md$') {
            $highest = [Math]::Max($highest, [int]$Matches[1])
        }
    }
}
if ($highest -ge 999999999) { throw 'ADR numbering limit reached.' }
$number = ($highest + 1).ToString('0000',[Globalization.CultureInfo]::InvariantCulture)
$relative = 'docs/architecture/adr-' + $number + '-' + $Slug + '.md'
$destination = Get-Destination $relative
$content = [IO.File]::ReadAllText($template)
if ($content -notmatch '(?m)^# ADR-NNNN:.*$' -or $content -notmatch '(?m)^YYYY-MM-DD\r?$') {
    throw ('ADR template must include an ADR-NNNN heading and YYYY-MM-DD on its own line: ' + $template)
}
# Use a match evaluator so literal dollar signs etc. are not substituted in titles.
$header = '# ADR-' + $number + ': ' + $Title.Trim()
$content = [regex]::Replace($content, '(?m)^# ADR-NNNN:[^\r\n]*', [Text.RegularExpressions.MatchEvaluator]{param($m) $header})
$date = Get-Date -Format 'yyyy-MM-dd'
$content = [regex]::Replace($content, '(?m)^YYYY-MM-DD(?=\r?$)', $date)
if ($PSCmdlet.ShouldProcess($destination, 'Create proposed ADR')) {
    Write-NewMarkdown $destination $content
    Write-Output ('Created ' + $relative)
}
