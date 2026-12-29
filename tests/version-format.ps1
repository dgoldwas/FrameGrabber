# Checks scripts\version-format.ps1. Run: powershell -File tests\version-format.ps1
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '..\scripts\version-format.ps1')
$script:failed = 0
function Check([string]$Name, [bool]$Ok) { if (!$Ok) { $script:failed++ }; "$(if ($Ok) { 'PASS' } else { 'FAIL' }) $Name" }
function Refuses([scriptblock]$Act) { try { & $Act; $false } catch { $true } }

foreach ($good in '2026.12.29.1', '2026.12.29.10') { Check "accepts $good" (Test-NewVersionFormat $good) }
foreach ($bad in '2026.12.29', '2026.12.29.01', '2026.12.29.0', '2026.12.9.1', '2026.13.29.1', '2026.12.29.1.1', 'v2026.12.29.1', '') {
  Check "refuses '$bad'" (!(Test-NewVersionFormat $bad))
  Check "won't release '$bad'" (Refuses { Assert-ReleaseVersion $bad @("v$bad") })
}
Check 'first of a day is .1' ((Get-NextVersion '2026.12.29' @('v2026.12.28', 'v2026.12.02')) -eq '2026.12.29.1')
Check 'no tags at all' ((Get-NextVersion '2026.12.29' @()) -eq '2026.12.29.1')
Check 'after an unnumbered one is .1' ((Get-NextVersion '2026.12.28' @('v2026.12.28')) -eq '2026.12.28.1')
Check 'after .01 is .2' ((Get-NextVersion '2026.12.28' @('v2026.12.28.01')) -eq '2026.12.28.2')
Check 'after .9 and .10 is .11' ((Get-NextVersion '2026.12.29' @('v2026.12.29.10', 'v2026.12.29.9')) -eq '2026.12.29.11')
Check 'releases the next one' (!(Refuses { Assert-ReleaseVersion '2026.12.28.2' @('v2026.12.28.01') }))
Check "won't repeat .01 as .1" (Refuses { Assert-ReleaseVersion '2026.12.28.1' @('v2026.12.28.01') })
Check "won't skip a number" (Refuses { Assert-ReleaseVersion '2026.12.29.2' @() })
Check 'builds an old release again' (!(Refuses { Assert-BuildVersion '2026.12.28' @('v2026.12.28') }))
Check "won't build a new unnumbered one" (Refuses { Assert-BuildVersion '2026.12.29' @('v2026.12.28') })
if ($script:failed) { throw "$($script:failed) failed" }
