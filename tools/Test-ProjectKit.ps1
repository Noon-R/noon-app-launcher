#requires -Version 5.1
$ErrorActionPreference = 'Stop'
$kit = Join-Path $PSScriptRoot 'ProjectKit.ps1'
$repo = Split-Path -Parent $PSScriptRoot
$fixtures = Join-Path $repo ('work/project-kit-' + [Guid]::NewGuid().ToString('N'))
$clean = Join-Path $fixtures '試験 [new]'
$existing = Join-Path $fixtures 'existing project'
$checks = 0

function Assert([bool]$Result,[string]$Label) {
    if (-not $Result) { throw ('FAIL: ' + $Label) }
    $script:checks++
    Write-Output ('PASS: ' + $Label)
}
function Read-Text([string]$File) { [IO.File]::ReadAllText($File) }
function Invoke-MustFail([scriptblock]$Body,[string]$Message) {
    $failed = $false
    try { & $Body | Out-Null }
    catch { $failed = $_.Exception.Message.Contains($Message) }
    Assert $failed $Message
}

& $kit init -Path $clean -Name '進行テスト' -WhatIf
Assert (-not (Test-Path -LiteralPath $clean)) 'WhatIf does not create the project'
& $kit init -Path $clean -Name '進行テスト'
$expected = 'agent.md','AGENTS.md','CLAUDE.md','docs/dev/PROJECT.md','docs/dev/HANDOFF.md','docs/dev/README.md','docs/dev/sessions/_template.md','docs/architecture/_template.md'
foreach ($rel in $expected) { Assert (Test-Path -LiteralPath (Join-Path $clean $rel) -PathType Leaf) ('Generated ' + $rel) }
Assert ((Read-Text (Join-Path $clean 'docs/dev/PROJECT.md')).StartsWith('# 進行テスト')) 'Project title stored in Unicode'
Assert ((Read-Text (Join-Path $clean 'AGENTS.md')).Contains('(agent.md)')) 'AGENTS.md points to common agent.md'
Assert ((Read-Text (Join-Path $clean 'CLAUDE.md')).Contains('(agent.md)')) 'CLAUDE.md points to common agent.md'
Assert (-not (Test-Path -LiteralPath (Join-Path $clean '.git'))) 'No Git repository auto-created'
foreach ($doc in (Get-ChildItem -LiteralPath $clean -File -Recurse -Filter '*.md')) {
    foreach ($match in [regex]::Matches((Read-Text $doc.FullName), '\]\(([^ )]+)\)')) {
        Assert (Test-Path -LiteralPath (Join-Path $doc.DirectoryName $match.Groups[1].Value)) ('Relative Markdown link: ' + $match.Groups[1].Value)
    }
}
$handoff = Join-Path $clean 'docs/dev/HANDOFF.md'
[IO.File]::WriteAllText($handoff,'existing handoff')
& $kit init -Path $clean -Name 'Do not replace'
Assert ((Read-Text $handoff) -ceq 'existing handoff') 'Repeated init keeps edited handoff'
[IO.Directory]::CreateDirectory($existing) | Out-Null
$agents = Join-Path $existing 'AGENTS.md'
[IO.File]::WriteAllText($agents, 'original agent rules')
& $kit init -Path $existing
Assert ((Read-Text $agents) -ceq 'original agent rules') 'Existing AGENTS.md preserved'
Assert (Test-Path -LiteralPath (Join-Path $existing 'agent.md')) 'Missing shared entry still added'
$first = Join-Path $clean 'docs/architecture/adr-0001-static-hosting.md'
& $kit adr -Path $clean -Title '配信構成 $1' -Slug static-hosting -WhatIf
Assert (-not (Test-Path -LiteralPath $first)) 'WhatIf does not allocate or write an ADR'
& $kit adr -Path $clean -Title '配信構成 $1' -Slug static-hosting
$note = Read-Text $first
Assert ($note.StartsWith('# ADR-0001: 配信構成 $1')) 'ADR has the literal title and assigned number'
Assert ($note.Contains('Proposed') -and $note.Contains((Get-Date -Format 'yyyy-MM-dd'))) 'ADR defaults to Proposed and gets the current date'
& $kit adr -Path $clean -Title '配置方式を再検討' -Slug static-hosting
Assert (Test-Path -LiteralPath (Join-Path $clean 'docs/architecture/adr-0002-static-hosting.md')) 'Second ADR advances even with the same slug'
Assert ((Read-Text $first) -ceq $note) 'Previous ADR unchanged'
Invoke-MustFail { & $kit adr -Path $clean -Title 'reject' -Slug '../escape' } 'Use an ASCII lowercase slug'
$blocked = Join-Path $fixtures 'conflict'
[IO.Directory]::CreateDirectory($blocked) | Out-Null
[IO.File]::WriteAllText((Join-Path $blocked 'docs'),'existing file')
Invoke-MustFail { & $kit init -Path $blocked } 'Expected a directory'
Assert (-not (Test-Path -LiteralPath (Join-Path $blocked 'agent.md'))) 'Conflict preflight creates no partial project'
Write-Output ('Passed ' + $checks + ' project kit checks. Fixtures are under ignored work/.')
