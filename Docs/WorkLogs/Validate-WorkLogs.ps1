param([string]$ProjectRoot = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path)
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath($ProjectRoot)
$docsRoot=Join-Path $root 'Docs/WorkLogs'
$files=@(Get-ChildItem -LiteralPath $docsRoot -Filter '*.md' -Recurse -File)
$files+=Get-Item -LiteralPath (Join-Path $root 'AGENTS.md')
$failures=[Collections.Generic.List[string]]::new()
$linkCount=0
foreach($file in $files) {
    $content=[IO.File]::ReadAllText($file.FullName)
    if($content.Contains([char]0xFFFD)) { $failures.Add('Replacement character: '+$file.Name) }
    foreach($match in [regex]::Matches($content,'\[[^\]]*\]\(([^)]+)\)')) {
        $target=$match.Groups[1].Value.Trim('<','>')
        if($target -match '^[a-zA-Z][a-zA-Z0-9+.-]*:' -or $target.StartsWith('#')) { continue }
        $target=($target -split '#',2)[0]
        if(-not $target) { continue }
        $target=[Uri]::UnescapeDataString($target)
        $absolute=[IO.Path]::GetFullPath((Join-Path $file.DirectoryName $target))
        $linkCount++
        if(-not (Test-Path -LiteralPath $absolute)) { $failures.Add('Missing link: '+$file.Name+' -> '+$target) }
    }
    $sensitivePatterns=@('gh[pousr]_[A-Za-z0-9]{20,}','github_pat_[A-Za-z0-9_]{20,}','AKIA[0-9A-Z]{16}','-----BEGIN (RSA |EC |OPENSSH )?PRIVATE KEY-----')
    foreach($pattern in $sensitivePatterns) {
        if($content -match $pattern) { $failures.Add('Potential credential pattern in '+$file.Name) }
    }
}
$inventory=Join-Path $docsRoot 'Evidence/Inventory.md'
$evidenceCount=0; $totalBytes=0L
foreach($line in [IO.File]::ReadAllLines($inventory)) {
    if($line -notmatch '^\|\s+\[') { continue }
    $cells=$line.Split('|')
    $match=[regex]::Match($cells[1],'\]\(([^)]+)\)')
    if(-not $match.Success) { $failures.Add('Malformed evidence row'); continue }
    $path=[IO.Path]::GetFullPath((Join-Path (Split-Path $inventory) $match.Groups[1].Value))
    $expectedSize=[long]$cells[4].Trim()
    $expectedHash=$cells[5].Trim()
    if(-not (Test-Path -LiteralPath $path)) { $failures.Add('Missing evidence'); continue }
    $actual=Get-Item -LiteralPath $path
    $hash=(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
    if($actual.Length -ne $expectedSize -or $hash -ne $expectedHash) { $failures.Add('Evidence mismatch: '+$actual.Name) }
    $evidenceCount++; $totalBytes+=$actual.Length
}
$logs=@(Get-ChildItem -LiteralPath $docsRoot -Filter '2026-*.md' -File)
foreach($log in $logs) {
    $content=[IO.File]::ReadAllText($log.FullName)
    if($content -notmatch '정량 검증 미완료' -or $content -notmatch '달성 정도|달성도|의도 대비' -or $content -notmatch '기여' -or $content -notmatch '미검증') {
        $failures.Add('Required record topic missing: '+$log.Name)
    }
}
if($logs.Count -lt 6) { $failures.Add('Expected at least the 5 historical stages and the initial recording work log') }
if($evidenceCount -ne 28) { $failures.Add('Expected 28 archived evidence files') }
$recordFiles=@(Get-Item -LiteralPath (Join-Path $root 'AGENTS.md'),(Join-Path $docsRoot 'LoggingPolicy.md'))
$canonical='의도한 행동/효과 → 관찰 가능한 목표/수용 기준 → 실제 결과/근거 → 방향/달성 정도 → 남은 격차'
foreach($file in $recordFiles) {
    if(-not [IO.File]::ReadAllText($file.FullName).Contains($canonical)) { $failures.Add('Canonical intent rule missing: '+$file.Name) }
}
$result=[ordered]@{
    checkedAtKst=[TimeZoneInfo]::ConvertTimeBySystemTimeZoneId([DateTime]::UtcNow,'Korea Standard Time').ToString('yyyy-MM-dd HH:mm:ss zzz')
    markdownFiles=$files.Count
    stageAndCurrentLogs=$logs.Count
    localLinkTargets=$linkCount
    brokenLinksOrOtherFailures=$failures.Count
    evidenceFiles=$evidenceCount
    evidenceBytes=$totalBytes
    credentialPatternScan='Markdown only; heuristic, not a complete secret audit'
    failures=@($failures)
}
$result | ConvertTo-Json -Depth 4
if($failures.Count -gt 0) { exit 1 }

exit 0
